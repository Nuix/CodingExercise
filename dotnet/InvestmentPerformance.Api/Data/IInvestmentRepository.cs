using InvestmentPerformance.Api.Domain;

namespace InvestmentPerformance.Api.Data;

public interface IInvestmentRepository
{
    /// <summary>
    /// The user's current investments: those that still have at least one purchase lot.
    /// Fully sold investments have no lots left and are excluded.
    /// </summary>
    Task<IReadOnlyList<Investment>> GetCurrentByUserAsync(long userId, CancellationToken cancellationToken);

    /// <summary>One of the user's investments with its purchases loaded. Scoping by user prevents cross-user access.</summary>
    Task<Investment?> GetByIdAndUserAsync(long id, long userId, CancellationToken cancellationToken);
}
