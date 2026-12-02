using InvestmentPerformance.Api;

namespace InvestmentPerformance.Tests;

public sealed class PerformanceTests
{
    [Theory]
    [InlineData(-1, "short-term")]
    [InlineData(0, "short-term")]
    [InlineData(1, "long-term")]
    public void TermChangesTheDayAfterThePurchaseAnniversary(int daysFromAnniversary, string expected)
    {
        var holding = new Holding(101, "Example Stock", 10m, 20m, 22m, new DateOnly(2023, 3, 1));
        var asOfDate = new DateOnly(2024, 3, 1).AddDays(daysFromAnniversary);

        Assert.Equal(expected, holding.GetPerformance(asOfDate).Term);
    }

    [Fact]
    public void LeapDayPurchaseUsesFebruary28AsTheNextYearsAnniversary()
    {
        var holding = new Holding(101, "Example Stock", 10m, 20m, 22m, new DateOnly(2024, 2, 29));

        Assert.Equal("short-term", holding.GetPerformance(new DateOnly(2025, 2, 28)).Term);
        Assert.Equal("long-term", holding.GetPerformance(new DateOnly(2025, 3, 1)).Term);
    }

    [Fact]
    public void FractionalSharesKeepPrecisionThroughTheCalculation()
    {
        var holding = new Holding(101, "Example Stock", 1.25m, 10.005m, 12.345m, new DateOnly(2025, 1, 1));

        var performance = holding.GetPerformance(new DateOnly(2025, 12, 1));

        Assert.Equal(15.43125m, performance.CurrentValue);
        Assert.Equal(2.925m, performance.TotalGainLoss);
    }

    [Theory]
    [InlineData(9, -2)]
    [InlineData(10, 0)]
    [InlineData(11, 2)]
    public void GainLossIsSigned(int currentPrice, int expected)
    {
        var holding = new Holding(101, "Example Stock", 2m, 10m, currentPrice, new DateOnly(2025, 1, 1));

        Assert.Equal((decimal)expected, holding.GetPerformance(new DateOnly(2025, 1, 1)).TotalGainLoss);
    }
}
