namespace InvestmentPerformance.Api.Pricing;

/// <summary>
/// Fixed-price stand-in for a market-data service. Symbols that are not listed (for example DLST, a
/// delisted security) have no price, which lets the "price unavailable" path be exercised end to end.
/// </summary>
public class StubPriceProvider(ILogger<StubPriceProvider> logger) : IPriceProvider
{
    private static readonly Dictionary<string, decimal> Prices = new()
    {
        ["ACME"] = 130.00m,
        ["CNTB"] = 101.25m,
        ["GEIF"] = 48.75m,
        ["INIT"] = 52.40m
    };

    public decimal GetCurrentPrice(string symbol)
    {
        if (!Prices.TryGetValue(symbol, out decimal price))
        {
            logger.LogWarning("No current price available for symbol {Symbol}", symbol);
            throw new PriceUnavailableException(symbol);
        }
        return price;
    }
}
