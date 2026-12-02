namespace InvestmentPerformance.Api;

public sealed record InvestmentSummary(int InvestmentId, string Name);

public sealed record InvestmentDetails(
    int InvestmentId,
    string Name,
    decimal NumberOfShares,
    decimal CostBasisPerShare,
    decimal CurrentValue,
    decimal CurrentPrice,
    string Term,
    decimal TotalGainLoss);

internal sealed record Holding(
    int InvestmentId,
    string Name,
    decimal NumberOfShares,
    decimal CostBasisPerShare,
    decimal CurrentPrice,
    DateOnly PurchasedOn)
{
    public InvestmentDetails GetPerformance(DateOnly asOfDate)
    {
        var currentValue = NumberOfShares * CurrentPrice;
        var purchaseValue = NumberOfShares * CostBasisPerShare;
        var term = asOfDate > PurchasedOn.AddYears(1) ? "long-term" : "short-term";

        return new InvestmentDetails(
            InvestmentId, Name, NumberOfShares, CostBasisPerShare,
            currentValue, CurrentPrice, term, currentValue - purchaseValue);
    }
}
