using InvestmentPerformance.Api.Domain;

namespace InvestmentPerformance.Api.Data;

/// <summary>
/// Sample data, identical to the data seeded by the Java implementation.
/// A fully sold investment is one with no purchase lots left (investment 4).
/// </summary>
public static class SeedData
{
    public static void Seed(InvestmentDbContext db)
    {
        if (db.Investments.Any())
        {
            return;
        }

        db.Investments.AddRange(
            new Investment
            {
                Id = 1, UserId = 1, Name = "ACME Corp", Symbol = "ACME", AssetType = AssetType.Stock,
                Purchases =
                [
                    new Purchase { Shares = 10m, PricePerShare = 100.00m, PurchaseDate = new DateOnly(2025, 1, 15) },
                    new Purchase { Shares = 5m, PricePerShare = 120.00m, PurchaseDate = new DateOnly(2026, 3, 1) }
                ]
            },
            new Investment
            {
                Id = 2, UserId = 1, Name = "Contoso 5% Corporate Bond", Symbol = "CNTB", AssetType = AssetType.Bond,
                Purchases = [new Purchase { Shares = 20m, PricePerShare = 98.50m, PurchaseDate = new DateOnly(2026, 6, 10) }]
            },
            new Investment
            {
                Id = 3, UserId = 1, Name = "Global Equity Index Fund", Symbol = "GEIF", AssetType = AssetType.MutualFund,
                Purchases = [new Purchase { Shares = 12.3456m, PricePerShare = 45.10m, PurchaseDate = new DateOnly(2025, 8, 20) }]
            },
            new Investment { Id = 4, UserId = 1, Name = "Legacy Holdings Inc", Symbol = "LGCY", AssetType = AssetType.Stock },
            new Investment
            {
                Id = 5, UserId = 2, Name = "Initech Inc", Symbol = "INIT", AssetType = AssetType.Stock,
                Purchases = [new Purchase { Shares = 8m, PricePerShare = 55.00m, PurchaseDate = new DateOnly(2026, 1, 10) }]
            },
            new Investment
            {
                Id = 6, UserId = 2, Name = "Delisted Corp", Symbol = "DLST", AssetType = AssetType.Stock,
                Purchases = [new Purchase { Shares = 5m, PricePerShare = 10.00m, PurchaseDate = new DateOnly(2025, 5, 5) }]
            });

        db.SaveChanges();
    }
}
