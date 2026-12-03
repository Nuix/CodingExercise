namespace InvestmentPerformance.Api.Domain;

/// <summary>
/// One buy transaction (a "lot") that makes up part of an <see cref="Investment"/>.
/// Shares are a decimal because mutual funds are commonly bought in fractions.
/// </summary>
public class Purchase
{
    public long Id { get; set; }
    public long InvestmentId { get; set; }
    public decimal Shares { get; set; }
    public decimal PricePerShare { get; set; }
    public DateOnly PurchaseDate { get; set; }
}
