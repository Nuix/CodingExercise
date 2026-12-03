namespace InvestmentPerformance.Api.Dtos;

/// <summary>The performance details of one investment, as returned by the API.</summary>
public sealed record InvestmentDetails(
    long Id,
    string Name,
    decimal Shares,
    decimal CostBasisPerShare,
    decimal CurrentPrice,
    decimal CurrentValue,
    string Term,
    decimal TotalGainLoss);
