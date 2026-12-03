namespace InvestmentPerformance.Api.Services;

/// <summary>Thrown when an investment does not exist, belongs to another user, or has been fully sold.</summary>
public class InvestmentNotFoundException(long userId, long investmentId)
    : Exception($"Investment {investmentId} was not found for user {userId}.");
