namespace InvestmentPerformance.Api.Dtos;

/// <summary>The single error shape returned for every failed request.</summary>
public sealed record ApiError(int Status, string Title, string Detail, string Path, DateTimeOffset Timestamp);
