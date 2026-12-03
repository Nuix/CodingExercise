namespace InvestmentPerformance.Api.Pricing;

/// <summary>Thrown when the current price of a security cannot be obtained.</summary>
public class PriceUnavailableException(string symbol)
    : Exception($"The current price for '{symbol}' is not available.");
