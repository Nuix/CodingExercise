using InvestmentPerformance.Api.Domain;

namespace InvestmentPerformance.Tests.Domain;

public class InvestmentPerformanceCalculatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 3);

    private readonly InvestmentPerformanceCalculator _calculator = new();

    private static Purchase Purchase(string shares, string price, DateOnly date) => new()
    {
        Shares = decimal.Parse(shares),
        PricePerShare = decimal.Parse(price),
        PurchaseDate = date
    };

    private PerformanceResult Calculate(decimal currentPrice, DateOnly today, params Purchase[] purchases) =>
        _calculator.Calculate(purchases, currentPrice, today);

    // ---- gain and loss ----

    [Fact]
    public void SinglePurchaseWithGain()
    {
        var result = Calculate(130.00m, Today, Purchase("10", "100.00", new DateOnly(2025, 1, 15)));

        Assert.Equal(10m, result.Shares);
        Assert.Equal(100.0000m, result.CostBasisPerShare);
        Assert.Equal(130.0000m, result.CurrentPrice);
        Assert.Equal(1300.00m, result.CurrentValue);
        Assert.Equal(300.00m, result.TotalGainLoss);
    }

    [Fact]
    public void SinglePurchaseWithLossIsNegative()
    {
        var result = Calculate(52.40m, Today, Purchase("8", "55.00", new DateOnly(2026, 1, 10)));

        Assert.Equal(419.20m, result.CurrentValue);
        Assert.Equal(-20.80m, result.TotalGainLoss);
    }

    [Fact]
    public void BreakEvenIsZero()
    {
        var result = Calculate(20.00m, Today, Purchase("5", "20.00", new DateOnly(2026, 5, 1)));

        Assert.Equal(0.00m, result.TotalGainLoss);
    }

    // ---- several purchases of the same investment ----

    private static readonly Purchase[] TwoPurchases =
    [
        Purchase("10", "100.00", new DateOnly(2025, 1, 15)),
        Purchase("5", "120.00", new DateOnly(2026, 3, 1))
    ];

    [Fact]
    public void CostBasisIsTheWeightedAverage()
    {
        var result = Calculate(130.00m, Today, TwoPurchases);

        // (10 x 100 + 5 x 120) / 15 = 1600 / 15
        Assert.Equal(15m, result.Shares);
        Assert.Equal(106.6667m, result.CostBasisPerShare);
    }

    [Fact]
    public void GainIsMeasuredAgainstWhatWasActuallyPaid()
    {
        var result = Calculate(130.00m, Today, TwoPurchases);

        Assert.Equal(1950.00m, result.CurrentValue);
        Assert.Equal(350.00m, result.TotalGainLoss);
    }

    [Fact]
    public void TermComesFromTheEarliestPurchase()
    {
        Assert.Equal(Term.Long, Calculate(130.00m, Today, TwoPurchases).Term);
    }

    [Fact]
    public void OrderOfPurchasesDoesNotMatter()
    {
        var result = Calculate(130.00m, Today, TwoPurchases[1], TwoPurchases[0]);

        Assert.Equal(Term.Long, result.Term);
        Assert.Equal(106.6667m, result.CostBasisPerShare);
    }

    // ---- term ----

    private Term TermForPurchaseOn(DateOnly purchaseDate, DateOnly today) =>
        Calculate(10.00m, today, Purchase("1", "10.00", purchaseDate)).Term;

    [Fact]
    public void BoughtTodayIsShort() => Assert.Equal(Term.Short, TermForPurchaseOn(Today, Today));

    [Fact]
    public void HeldExactlyOneYearIsStillShort() =>
        Assert.Equal(Term.Short, TermForPurchaseOn(new DateOnly(2025, 12, 3), Today));

    [Fact]
    public void HeldOneYearAndOneDayIsLong() =>
        Assert.Equal(Term.Long, TermForPurchaseOn(new DateOnly(2025, 12, 2), Today));

    [Fact]
    public void HeldOneDayShortOfAYearIsShort() =>
        Assert.Equal(Term.Short, TermForPurchaseOn(new DateOnly(2025, 12, 4), Today));

    [Fact]
    public void LeapDayPurchaseBecomesLongAfterTheAnniversary()
    {
        var leapDay = new DateOnly(2024, 2, 29);

        // The anniversary of 29 Feb 2024 is treated as 28 Feb 2025.
        Assert.Equal(Term.Short, TermForPurchaseOn(leapDay, new DateOnly(2025, 2, 28)));
        Assert.Equal(Term.Long, TermForPurchaseOn(leapDay, new DateOnly(2025, 3, 1)));
    }

    // ---- precision and rounding ----

    [Fact]
    public void FractionalSharesAreSupported()
    {
        var result = Calculate(48.75m, Today, Purchase("12.3456", "45.10", new DateOnly(2025, 8, 20)));

        Assert.Equal(12.3456m, result.Shares);
        // 12.3456 x 48.75 = 601.848 and 12.3456 x 45.10 = 556.78656
        Assert.Equal(601.85m, result.CurrentValue);
        Assert.Equal(45.06m, result.TotalGainLoss);
    }

    [Fact]
    public void RoundsHalfUpAtTheOutputOnly()
    {
        // value = 1 x 1.005 = 1.005 and paid = 1.00, so the unrounded gain is 0.005 and rounds up to 0.01.
        var result = Calculate(1.005m, Today, Purchase("1", "1.00", new DateOnly(2026, 1, 1)));

        Assert.Equal(1.01m, result.CurrentValue);
        Assert.Equal(0.01m, result.TotalGainLoss);
    }

    [Fact]
    public void NegativeHalfRoundsAwayFromZero()
    {
        var result = Calculate(0.995m, Today, Purchase("1", "1.00", new DateOnly(2026, 1, 1)));

        Assert.Equal(-0.01m, result.TotalGainLoss);
    }

    [Fact]
    public void SharesAreReturnedWithoutTrailingZeros()
    {
        var result = Calculate(10.00m, Today, Purchase("15.000000", "10.00", new DateOnly(2026, 1, 1)));

        Assert.Equal("15", result.Shares.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void MoneyAndPricesKeepTheirFixedNumberOfDecimals()
    {
        var result = Calculate(130m, Today, Purchase("10", "100", new DateOnly(2025, 1, 15)));
        var invariant = System.Globalization.CultureInfo.InvariantCulture;

        Assert.Equal("100.0000", result.CostBasisPerShare.ToString(invariant));
        Assert.Equal("130.0000", result.CurrentPrice.ToString(invariant));
        Assert.Equal("1300.00", result.CurrentValue.ToString(invariant));
        Assert.Equal("300.00", result.TotalGainLoss.ToString(invariant));
    }

    // ---- invalid input ----

    [Fact]
    public void NoPurchasesIsRejected() =>
        Assert.Throws<ArgumentException>(() => _calculator.Calculate([], 10m, Today));

    [Fact]
    public void NegativeCurrentPriceIsRejected() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Calculate(-1m, Today, Purchase("1", "10.00", Today)));

    [Fact]
    public void ZeroSharePurchaseIsRejected() =>
        Assert.Throws<ArgumentException>(() =>
            Calculate(10m, Today, Purchase("0", "10.00", Today)));
}
