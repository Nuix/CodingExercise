namespace InvestmentPerformance.Api.Domain;

/// <summary>
/// A user's holding in one security, made up of one or more <see cref="Purchase"/> lots.
/// An investment with no remaining lots has been fully sold and is not a "current" investment.
/// </summary>
public class Investment
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public required string Name { get; set; }
    public required string Symbol { get; set; }
    public AssetType AssetType { get; set; }
    public List<Purchase> Purchases { get; set; } = [];
}
