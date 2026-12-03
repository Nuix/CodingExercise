namespace InvestmentPerformance.Api.Domain;

/// <summary>
/// How long an investment has been owned. Held for one year or less is <see cref="Short"/>;
/// held for more than one year is <see cref="Long"/>.
/// </summary>
public enum Term
{
    Short,
    Long
}
