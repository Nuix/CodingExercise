using System.ComponentModel.DataAnnotations;
using InvestmentPerformance.Api.Dtos;
using InvestmentPerformance.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace InvestmentPerformance.Api.Controllers;

[ApiController]
[Route("api/v1/users/{userId}/investments")]
public class InvestmentsController(IInvestmentService service) : ControllerBase
{
    /// <summary>Lists the user's current investments (id and name).</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<InvestmentSummary>>> List(
        [Range(1, long.MaxValue)] long userId, CancellationToken cancellationToken) =>
        Ok(await service.ListCurrentInvestmentsAsync(userId, cancellationToken));

    /// <summary>Returns the performance details of one of the user's investments.</summary>
    [HttpGet("{investmentId}")]
    public async Task<ActionResult<InvestmentDetails>> Details(
        [Range(1, long.MaxValue)] long userId,
        [Range(1, long.MaxValue)] long investmentId,
        CancellationToken cancellationToken) =>
        Ok(await service.GetInvestmentDetailsAsync(userId, investmentId, cancellationToken));
}
