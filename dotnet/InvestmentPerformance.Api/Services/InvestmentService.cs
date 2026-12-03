using InvestmentPerformance.Api.Data;
using InvestmentPerformance.Api.Domain;
using InvestmentPerformance.Api.Dtos;
using InvestmentPerformance.Api.Pricing;

namespace InvestmentPerformance.Api.Services;

public class InvestmentService(
    IInvestmentRepository repository,
    IPriceProvider priceProvider,
    InvestmentPerformanceCalculator calculator,
    TimeProvider timeProvider,
    ILogger<InvestmentService> logger) : IInvestmentService
{
    public async Task<IReadOnlyList<InvestmentSummary>> ListCurrentInvestmentsAsync(
        long userId, CancellationToken cancellationToken)
    {
        IReadOnlyList<Investment> investments = await repository.GetCurrentByUserAsync(userId, cancellationToken);
        logger.LogInformation("Found {Count} current investment(s) for user {UserId}", investments.Count, userId);
        return investments.Select(i => new InvestmentSummary(i.Id, i.Name)).ToList();
    }

    public async Task<InvestmentDetails> GetInvestmentDetailsAsync(
        long userId, long investmentId, CancellationToken cancellationToken)
    {
        Investment? investment = await repository.GetByIdAndUserAsync(investmentId, userId, cancellationToken);
        if (investment is null || investment.Purchases.Count == 0)
        {
            logger.LogWarning("Investment {InvestmentId} not found for user {UserId}", investmentId, userId);
            throw new InvestmentNotFoundException(userId, investmentId);
        }

        decimal currentPrice = priceProvider.GetCurrentPrice(investment.Symbol);
        DateOnly today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        PerformanceResult result = calculator.Calculate(investment.Purchases, currentPrice, today);

        logger.LogInformation(
            "Calculated performance for investment {InvestmentId} of user {UserId}: term={Term}, gainLoss={GainLoss}",
            investmentId, userId, result.Term, result.TotalGainLoss);

        return new InvestmentDetails(
            investment.Id,
            investment.Name,
            result.Shares,
            result.CostBasisPerShare,
            result.CurrentPrice,
            result.CurrentValue,
            result.Term.ToString(),
            result.TotalGainLoss);
    }
}
