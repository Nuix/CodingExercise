namespace InvestmentPerformance.Api.Domain;

/// <summary>
/// Pure business logic for investment performance. It has no framework dependencies, and "today" is
/// passed in, so results are fully deterministic and easy to test.
/// <list type="bullet">
///   <item>shares = sum of shares over all purchases</item>
///   <item>total paid = sum of (shares x price per share) over all purchases</item>
///   <item>cost basis per share = total paid / shares (the weighted average when there are several purchases)</item>
///   <item>current value = shares x current price</item>
///   <item>total gain/loss = current value - total paid</item>
///   <item>term = Long when the earliest purchase is more than one calendar year old, otherwise Short</item>
/// </list>
/// Intermediate values keep full precision; rounding is applied only to the returned values.
/// </summary>
public class InvestmentPerformanceCalculator
{
    internal const int PriceScale = 4;
    internal const int MoneyScale = 2;

    public PerformanceResult Calculate(IReadOnlyList<Purchase> purchases, decimal currentPrice, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(purchases);
        if (purchases.Count == 0)
        {
            throw new ArgumentException("At least one purchase is required to calculate performance.", nameof(purchases));
        }
        if (currentPrice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(currentPrice), "Current price must not be negative.");
        }

        decimal totalShares = 0m;
        decimal totalPaid = 0m;
        foreach (Purchase purchase in purchases)
        {
            if (purchase.Shares <= 0)
            {
                throw new ArgumentException("Purchase shares must be greater than zero.", nameof(purchases));
            }
            if (purchase.PricePerShare < 0)
            {
                throw new ArgumentException("Purchase price must not be negative.", nameof(purchases));
            }
            totalShares += purchase.Shares;
            totalPaid += purchase.Shares * purchase.PricePerShare;
        }

        decimal costBasisPerShare = totalPaid / totalShares;
        decimal currentValue = totalShares * currentPrice;
        decimal totalGainLoss = currentValue - totalPaid;

        return new PerformanceResult(
            NormalizeShares(totalShares),
            Round(costBasisPerShare, PriceScale),
            Round(currentPrice, PriceScale),
            Round(currentValue, MoneyScale),
            TermFor(purchases, today),
            Round(totalGainLoss, MoneyScale));
    }

    /// <summary>
    /// Owned for one year or less is Short; more than one year is Long. The cut-off is calendar based
    /// (earliest purchase date plus one year), so exactly one year is still Short and leap days are handled.
    /// </summary>
    private static Term TermFor(IReadOnlyList<Purchase> purchases, DateOnly today)
    {
        DateOnly earliest = purchases.Min(p => p.PurchaseDate);
        return earliest.AddYears(1) < today ? Term.Long : Term.Short;
    }

    /// <summary>Rounds half away from zero (the same as HALF_UP) and pads to exactly <paramref name="scale"/> decimals.</summary>
    private static decimal Round(decimal value, int scale)
    {
        decimal rounded = Math.Round(value, scale, MidpointRounding.AwayFromZero);
        // Adding a zero with the wanted scale makes 130 serialize as 130.0000 rather than 130.
        return rounded + new decimal(0, 0, 0, false, (byte)scale);
    }

    /// <summary>Drops insignificant trailing zeros (15.000000 becomes 15).</summary>
    private static decimal NormalizeShares(decimal shares) => shares / 1.0000000000000000000000000000m;
}
