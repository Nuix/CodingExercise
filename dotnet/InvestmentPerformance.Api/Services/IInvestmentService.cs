using InvestmentPerformance.Api.Dtos;

namespace InvestmentPerformance.Api.Services;

public interface IInvestmentService
{
    /// <summary>The user's current investments (id and name). A user with none gets an empty list.</summary>
    Task<IReadOnlyList<InvestmentSummary>> ListCurrentInvestmentsAsync(long userId, CancellationToken cancellationToken);

    /// <summary>Performance details of one of the user's investments.</summary>
    /// <exception cref="InvestmentNotFoundException">It does not exist, belongs to another user, or has no shares left.</exception>
    /// <exception cref="Pricing.PriceUnavailableException">No current price can be obtained.</exception>
    Task<InvestmentDetails> GetInvestmentDetailsAsync(long userId, long investmentId, CancellationToken cancellationToken);
}
