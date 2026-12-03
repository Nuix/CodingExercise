using System.Net;
using System.Text.Json;

namespace InvestmentPerformance.Tests.Api;

public class InvestmentApiTests(InvestmentApiFactory factory) : IClassFixture<InvestmentApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<(HttpStatusCode Status, string Body, JsonElement Json)> GetAsync(string path)
    {
        var response = await _client.GetAsync(path);
        var body = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, body, JsonDocument.Parse(body).RootElement);
    }

    [Fact]
    public async Task ListsCurrentInvestmentsExcludingSoldOnes()
    {
        var (status, _, json) = await GetAsync("/api/v1/users/1/investments");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(3, json.GetArrayLength());
        Assert.Equal(1, json[0].GetProperty("id").GetInt64());
        Assert.Equal("ACME Corp", json[0].GetProperty("name").GetString());
        Assert.Equal(2, json[1].GetProperty("id").GetInt64());
        Assert.Equal(3, json[2].GetProperty("id").GetInt64());
        Assert.False(json[0].TryGetProperty("shares", out _));
    }

    [Fact]
    public async Task ListIsEmptyForUserWithNoInvestments()
    {
        var (status, _, json) = await GetAsync("/api/v1/users/999/investments");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(0, json.GetArrayLength());
    }

    [Fact]
    public async Task StockWithTwoPurchasesHasWeightedAverageCostBasisAndLongTermGain()
    {
        var (status, body, json) = await GetAsync("/api/v1/users/1/investments/1");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(1, json.GetProperty("id").GetInt64());
        Assert.Equal("ACME Corp", json.GetProperty("name").GetString());
        Assert.Equal(15m, json.GetProperty("shares").GetDecimal());
        Assert.Equal(106.6667m, json.GetProperty("costBasisPerShare").GetDecimal());
        Assert.Equal(130m, json.GetProperty("currentPrice").GetDecimal());
        Assert.Equal(1950m, json.GetProperty("currentValue").GetDecimal());
        Assert.Equal("Long", json.GetProperty("term").GetString());
        Assert.Equal(350m, json.GetProperty("totalGainLoss").GetDecimal());

        // The exact JSON text matches the Java implementation.
        Assert.Equal(
            """{"id":1,"name":"ACME Corp","shares":15,"costBasisPerShare":106.6667,"currentPrice":130.0000,"currentValue":1950.00,"term":"Long","totalGainLoss":350.00}""",
            body);
    }

    [Fact]
    public async Task BondDetailsAreShortTerm()
    {
        var (status, _, json) = await GetAsync("/api/v1/users/1/investments/2");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(20m, json.GetProperty("shares").GetDecimal());
        Assert.Equal(98.5m, json.GetProperty("costBasisPerShare").GetDecimal());
        Assert.Equal(2025m, json.GetProperty("currentValue").GetDecimal());
        Assert.Equal("Short", json.GetProperty("term").GetString());
        Assert.Equal(55m, json.GetProperty("totalGainLoss").GetDecimal());
    }

    [Fact]
    public async Task MutualFundSupportsFractionalShares()
    {
        var (status, _, json) = await GetAsync("/api/v1/users/1/investments/3");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(12.3456m, json.GetProperty("shares").GetDecimal());
        Assert.Equal(601.85m, json.GetProperty("currentValue").GetDecimal());
        Assert.Equal("Long", json.GetProperty("term").GetString());
        Assert.Equal(45.06m, json.GetProperty("totalGainLoss").GetDecimal());
    }

    [Fact]
    public async Task LossIsReportedAsNegative()
    {
        var (status, _, json) = await GetAsync("/api/v1/users/2/investments/5");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(-20.80m, json.GetProperty("totalGainLoss").GetDecimal());
        Assert.Equal("Short", json.GetProperty("term").GetString());
    }

    [Fact]
    public async Task AnotherUsersInvestmentIsNotFound()
    {
        var (status, _, json) = await GetAsync("/api/v1/users/2/investments/1");

        Assert.Equal(HttpStatusCode.NotFound, status);
        Assert.Equal(404, json.GetProperty("status").GetInt32());
        Assert.Equal("Not Found", json.GetProperty("title").GetString());
        Assert.Equal("/api/v1/users/2/investments/1", json.GetProperty("path").GetString());
    }

    [Fact]
    public async Task FullySoldInvestmentIsNotFound()
    {
        var (status, _, _) = await GetAsync("/api/v1/users/1/investments/4");

        Assert.Equal(HttpStatusCode.NotFound, status);
    }

    [Fact]
    public async Task UnknownInvestmentIsNotFound()
    {
        var (status, _, _) = await GetAsync("/api/v1/users/1/investments/12345");

        Assert.Equal(HttpStatusCode.NotFound, status);
    }

    [Fact]
    public async Task UnavailablePriceIsServiceUnavailableWithoutLeakingDetails()
    {
        var (status, _, json) = await GetAsync("/api/v1/users/2/investments/6");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
        Assert.Equal(503, json.GetProperty("status").GetInt32());
        Assert.DoesNotContain("DLST", json.GetProperty("detail").GetString());
    }

    [Theory]
    [InlineData("/api/v1/users/abc/investments")]
    [InlineData("/api/v1/users/0/investments")]
    [InlineData("/api/v1/users/-1/investments")]
    [InlineData("/api/v1/users/1/investments/-5")]
    [InlineData("/api/v1/users/1/investments/xyz")]
    public async Task InvalidIdsAreBadRequest(string path)
    {
        var (status, _, json) = await GetAsync(path);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(400, json.GetProperty("status").GetInt32());
        Assert.Equal("Bad Request", json.GetProperty("title").GetString());
    }

    [Fact]
    public async Task UnknownPathIsNotFoundWithErrorBody()
    {
        var (status, _, json) = await GetAsync("/api/v1/nothing-here");

        Assert.Equal(HttpStatusCode.NotFound, status);
        Assert.Equal(404, json.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task UnsupportedMethodIsRejected()
    {
        var response = await _client.PostAsync("/api/v1/users/1/investments", null);
        var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.Equal(405, json.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task EveryResponseCarriesARequestId()
    {
        var response = await _client.GetAsync("/api/v1/users/1/investments");

        Assert.True(response.Headers.Contains("X-Request-Id"));
    }
}
