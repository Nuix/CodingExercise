using InvestmentPerformance.Api.Pricing;
using Microsoft.Extensions.Logging.Abstractions;

namespace InvestmentPerformance.Tests.Pricing;

public class StubPriceProviderTests
{
    private readonly StubPriceProvider _provider = new(NullLogger<StubPriceProvider>.Instance);

    [Fact]
    public void ReturnsThePriceOfAKnownSymbol() => Assert.Equal(130.00m, _provider.GetCurrentPrice("ACME"));

    [Fact]
    public void UnknownSymbolHasNoPrice()
    {
        var ex = Assert.Throws<PriceUnavailableException>(() => _provider.GetCurrentPrice("DLST"));

        Assert.Contains("DLST", ex.Message);
    }
}
