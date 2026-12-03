using InvestmentPerformance.Api.Data;
using InvestmentPerformance.Api.Domain;
using InvestmentPerformance.Api.Dtos;
using InvestmentPerformance.Api.Pricing;
using InvestmentPerformance.Api.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace InvestmentPerformance.Tests.Services;

public class InvestmentServiceTests
{
    private readonly IInvestmentRepository _repository = Substitute.For<IInvestmentRepository>();
    private readonly IPriceProvider _priceProvider = Substitute.For<IPriceProvider>();
    private readonly InvestmentService _service;

    public InvestmentServiceTests()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero));
        _service = new InvestmentService(
            _repository, _priceProvider, new InvestmentPerformanceCalculator(), clock,
            NullLogger<InvestmentService>.Instance);
    }

    private static Investment NewInvestment(long id, long userId, string name, string symbol, params Purchase[] purchases) =>
        new() { Id = id, UserId = userId, Name = name, Symbol = symbol, Purchases = [.. purchases] };

    private static Purchase NewPurchase(decimal shares, decimal price, DateOnly date) =>
        new() { Shares = shares, PricePerShare = price, PurchaseDate = date };

    [Fact]
    public async Task ListReturnsIdAndNameOfCurrentInvestments()
    {
        _repository.GetCurrentByUserAsync(1, Arg.Any<CancellationToken>()).Returns(
        [
            NewInvestment(1, 1, "ACME Corp", "ACME"),
            NewInvestment(2, 1, "Contoso Bond", "CNTB")
        ]);

        var result = await _service.ListCurrentInvestmentsAsync(1, CancellationToken.None);

        Assert.Equal([new InvestmentSummary(1, "ACME Corp"), new InvestmentSummary(2, "Contoso Bond")], result);
    }

    [Fact]
    public async Task ListIsEmptyWhenUserHasNoInvestments()
    {
        _repository.GetCurrentByUserAsync(99, Arg.Any<CancellationToken>()).Returns([]);

        var result = await _service.ListCurrentInvestmentsAsync(99, CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task DetailsAreCalculatedFromPurchasesAndCurrentPrice()
    {
        var acme = NewInvestment(1, 1, "ACME Corp", "ACME",
            NewPurchase(10, 100.00m, new DateOnly(2025, 1, 15)),
            NewPurchase(5, 120.00m, new DateOnly(2026, 3, 1)));
        _repository.GetByIdAndUserAsync(1, 1, Arg.Any<CancellationToken>()).Returns(acme);
        _priceProvider.GetCurrentPrice("ACME").Returns(130.00m);

        var details = await _service.GetInvestmentDetailsAsync(1, 1, CancellationToken.None);

        Assert.Equal(1, details.Id);
        Assert.Equal("ACME Corp", details.Name);
        Assert.Equal(15m, details.Shares);
        Assert.Equal(106.6667m, details.CostBasisPerShare);
        Assert.Equal(130.0000m, details.CurrentPrice);
        Assert.Equal(1950.00m, details.CurrentValue);
        Assert.Equal("Long", details.Term);
        Assert.Equal(350.00m, details.TotalGainLoss);
    }

    [Fact]
    public async Task TermUsesTheInjectedClockNotTheSystemClock()
    {
        var recent = NewInvestment(2, 1, "Contoso Bond", "CNTB",
            NewPurchase(20, 98.50m, new DateOnly(2026, 6, 10)));
        _repository.GetByIdAndUserAsync(2, 1, Arg.Any<CancellationToken>()).Returns(recent);
        _priceProvider.GetCurrentPrice("CNTB").Returns(101.25m);

        var details = await _service.GetInvestmentDetailsAsync(1, 2, CancellationToken.None);

        Assert.Equal("Short", details.Term);
    }

    [Fact]
    public async Task UnknownOrOtherUsersInvestmentIsNotFound()
    {
        _repository.GetByIdAndUserAsync(5, 1, Arg.Any<CancellationToken>()).Returns((Investment?)null);

        await Assert.ThrowsAsync<InvestmentNotFoundException>(() =>
            _service.GetInvestmentDetailsAsync(1, 5, CancellationToken.None));
        _priceProvider.DidNotReceiveWithAnyArgs().GetCurrentPrice(default!);
    }

    [Fact]
    public async Task FullySoldInvestmentWithNoPurchasesIsNotFound()
    {
        _repository.GetByIdAndUserAsync(4, 1, Arg.Any<CancellationToken>())
            .Returns(NewInvestment(4, 1, "Legacy Holdings Inc", "LGCY"));

        await Assert.ThrowsAsync<InvestmentNotFoundException>(() =>
            _service.GetInvestmentDetailsAsync(1, 4, CancellationToken.None));
        _priceProvider.DidNotReceiveWithAnyArgs().GetCurrentPrice(default!);
    }

    [Fact]
    public async Task PriceFailureIsPropagatedSoTheApiCanReportServiceUnavailable()
    {
        var delisted = NewInvestment(6, 2, "Delisted Corp", "DLST",
            NewPurchase(5, 10.00m, new DateOnly(2025, 5, 5)));
        _repository.GetByIdAndUserAsync(6, 2, Arg.Any<CancellationToken>()).Returns(delisted);
        _priceProvider.GetCurrentPrice("DLST").Returns(_ => throw new PriceUnavailableException("DLST"));

        await Assert.ThrowsAsync<PriceUnavailableException>(() =>
            _service.GetInvestmentDetailsAsync(2, 6, CancellationToken.None));
    }
}
