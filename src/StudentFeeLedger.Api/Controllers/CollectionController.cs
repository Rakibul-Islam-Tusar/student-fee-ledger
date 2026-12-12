using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Models.DTOs;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/branches/{branchId:int}/collections")]
public sealed class CollectionController(ICollectionService collectionService)
    : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<BranchCollectionResponse>> Get(
        int branchId,
        [FromQuery] DateOnly date,
        CancellationToken cancellationToken)
    {
        if (date == default)
        {
            return ValidationProblem("A collection date is required.");
        }

        var report = await collectionService.GetAsync(
            branchId,
            date,
            cancellationToken);
        return report is null ? NotFound() : Ok(report);
    }
}
