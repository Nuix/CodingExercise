namespace InvestmentPerformance.Api;

internal static class InvestmentEndpoints
{
    public static void MapInvestments(this RouteGroupBuilder group)
    {
        group.MapGet("", ListAsync);
        group.MapGet("/{investmentId}", GetAsync);
    }

    private static async Task<IResult> ListAsync(
        int userId, IInvestmentStore store, CancellationToken cancellationToken)
    {
        if (userId <= 0)
            return InvalidId(nameof(userId));

        var investments = await store.ListAsync(userId, cancellationToken);
        return investments is null
            ? Results.Problem(title: "User not found", statusCode: StatusCodes.Status404NotFound)
            : Results.Ok(investments);
    }

    private static async Task<IResult> GetAsync(
        int userId, int investmentId, IInvestmentStore store, TimeProvider clock,
        CancellationToken cancellationToken)
    {
        if (userId <= 0)
            return InvalidId(nameof(userId));

        if (investmentId <= 0)
            return InvalidId(nameof(investmentId));

        var holding = await store.FindAsync(userId, investmentId, cancellationToken);
        if (holding is null)
            return Results.Problem(title: "Investment not found", statusCode: StatusCodes.Status404NotFound);

        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        return Results.Ok(holding.GetPerformance(today));
    }

    private static IResult InvalidId(string parameter) =>
        Results.ValidationProblem(new Dictionary<string, string[]>
        {
            [parameter] = ["The ID must be a positive integer."]
        });
}
