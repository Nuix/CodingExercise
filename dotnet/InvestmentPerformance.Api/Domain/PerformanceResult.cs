namespace InvestmentPerformance.Api.Domain;

/// <summary>
/// The calculated performance of an investment. All values are already rounded for presentation:
/// per-share prices to 4 decimal places, money amounts to 2.
/// </summary>
public sealed record PerformanceResult(
    decimal Shares,
    decimal CostBasisPerShare,
    decimal CurrentPrice,
    decimal CurrentValue,
    Term Term,
    decimal TotalGainLoss);
