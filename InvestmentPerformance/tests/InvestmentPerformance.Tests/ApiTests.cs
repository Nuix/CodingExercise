using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using InvestmentPerformance.Api;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace InvestmentPerformance.Tests;

public sealed class ApiTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task ListsOnlyInvestmentIdsAndNamesForTheRequestedUser()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/users/1/investments");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore is true);
        var investments = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(new[] { 101, 102, 103 },
            investments.EnumerateArray().Select(item => item.GetProperty("investmentId").GetInt32()));
        Assert.All(investments.EnumerateArray(), item =>
        {
            Assert.Equal(2, item.EnumerateObject().Count());
            Assert.False(string.IsNullOrWhiteSpace(item.GetProperty("name").GetString()));
        });

        var otherUser = await client.GetFromJsonAsync<InvestmentSummary[]>("/api/users/2/investments");
        Assert.Equal(101, Assert.Single(otherUser!).InvestmentId);
    }

    [Fact]
    public async Task ReturnsEmptyListForAnExistingUserWithoutHoldings()
    {
        using var client = factory.CreateClient();

        var investments = await client.GetFromJsonAsync<InvestmentSummary[]>("/api/users/3/investments");

        Assert.NotNull(investments);
        Assert.Empty(investments);
    }

    [Fact]
    public async Task ReturnsAllPerformanceFieldsAndUsesTheRequestedUsersHolding()
    {
        using var testHost = factory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.Replace(
                ServiceDescriptor.Singleton<TimeProvider>(new FixedClock()))));
        using var client = testHost.CreateClient();
        using var response = await client.GetAsync("/api/users/1/investments/101");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var details = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(101, details.GetProperty("investmentId").GetInt32());
        Assert.Equal("Example Technology Stock", details.GetProperty("name").GetString());
        Assert.Equal(12.5m, details.GetProperty("numberOfShares").GetDecimal());
        Assert.Equal(80m, details.GetProperty("costBasisPerShare").GetDecimal());
        Assert.Equal(1175m, details.GetProperty("currentValue").GetDecimal());
        Assert.Equal(94m, details.GetProperty("currentPrice").GetDecimal());
        Assert.Equal("long-term", details.GetProperty("term").GetString());
        Assert.Equal(175m, details.GetProperty("totalGainLoss").GetDecimal());

        var otherUser = await client.GetFromJsonAsync<InvestmentDetails>("/api/users/2/investments/101");
        Assert.NotNull(otherUser);
        Assert.Equal(2m, otherUser.NumberOfShares);
        Assert.Equal(18m, otherUser.TotalGainLoss);
        Assert.Equal("short-term", otherUser.Term);
    }

    [Theory]
    [InlineData("/api/users/99/investments")]
    [InlineData("/api/users/99/investments/101")]
    [InlineData("/api/users/1/investments/999")]
    [InlineData("/api/users/2/investments/102")]
    public async Task ReturnsProblemDetailsForMissingResources(string path)
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(path);

        await AssertProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("/api/users/0/investments")]
    [InlineData("/api/users/-1/investments/101")]
    [InlineData("/api/users/1/investments/-1")]
    [InlineData("/api/users/nope/investments")]
    [InlineData("/api/users/2147483648/investments")]
    [InlineData("/api/users/1/investments/nope")]
    public async Task ReturnsProblemDetailsForInvalidIds(string path)
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(path);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UnexpectedStoreExceptionReturnsGenericProblemDetails()
    {
        using var testHost = factory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.Replace(
                ServiceDescriptor.Singleton<IInvestmentStore>(new FailingStore()))));
        using var client = testHost.CreateClient();
        using var response = await client.GetAsync("/api/users/1/investments");

        await AssertProblemAsync(response, HttpStatusCode.InternalServerError);
        Assert.DoesNotContain("Internal provider error", await response.Content.ReadAsStringAsync());
        Assert.True(response.Headers.CacheControl?.NoStore is true);
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)expected, body.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("traceId").GetString()));
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    }

    private sealed class FailingStore : IInvestmentStore
    {
        public ValueTask<IReadOnlyList<InvestmentSummary>?> ListAsync(
            int userId, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Internal provider error");

        public ValueTask<Holding?> FindAsync(int userId, int investmentId, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Internal provider error");
    }
}
