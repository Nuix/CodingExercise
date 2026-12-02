namespace InvestmentPerformance.Api;

internal interface IInvestmentStore
{
    // Null indicates an unknown user. An empty list indicates a user without open holdings.
    ValueTask<IReadOnlyList<InvestmentSummary>?> ListAsync(int userId, CancellationToken cancellationToken);
    ValueTask<Holding?> FindAsync(int userId, int investmentId, CancellationToken cancellationToken);
}

internal sealed class DemoInvestmentStore(TimeProvider clock) : IInvestmentStore
{
    private readonly Dictionary<int, Holding[]> _holdingsByUser =
        CreateHoldings(DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime));

    public ValueTask<IReadOnlyList<InvestmentSummary>?> ListAsync(
        int userId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<InvestmentSummary>? investments =
            _holdingsByUser.TryGetValue(userId, out var holdings)
                ? holdings.Select(holding => new InvestmentSummary(holding.InvestmentId, holding.Name)).ToArray()
                : null;

        return ValueTask.FromResult(investments);
    }

    public ValueTask<Holding?> FindAsync(int userId, int investmentId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var holding = _holdingsByUser.TryGetValue(userId, out var holdings)
            ? Array.Find(holdings, holding => holding.InvestmentId == investmentId)
            : null;

        return ValueTask.FromResult(holding);
    }

    private static Dictionary<int, Holding[]> CreateHoldings(DateOnly today) => new()
    {
        [1] =
        [
            new(101, "Example Technology Stock", 12.5m, 80m, 94m, today.AddMonths(-18)),
            new(102, "Example Municipal Bond", 5m, 100m, 97.50m, today.AddMonths(-6)),
            new(103, "Example Index Mutual Fund", 42.25m, 30m, 30m, today.AddMonths(-9))
        ],
        [2] = [new(101, "Example Technology Stock", 2m, 85m, 94m, today.AddMonths(-3))],
        [3] = []
    };
}
