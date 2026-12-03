namespace InvestmentPerformance.Api.Pricing;

/// <summary>
/// Source of current market prices. In production this would call a market-data service;
/// this exercise ships a stub implementation.
/// </summary>
public interface IPriceProvider
{
    /// <summary>The current price of one share of the given symbol.</summary>
    /// <exception cref="PriceUnavailableException">No current price can be obtained for the symbol.</exception>
    decimal GetCurrentPrice(string symbol);
}
