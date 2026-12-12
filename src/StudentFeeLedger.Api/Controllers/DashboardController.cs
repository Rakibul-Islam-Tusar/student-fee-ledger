using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Models.DTOs;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public sealed class DashboardController(IDashboardService dashboardService)
    : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DashboardResponse>> Get(
        [FromQuery] int days = 7,
        [FromQuery] int? branchId = null,
        CancellationToken cancellationToken = default)
    {
        return Ok(await dashboardService.GetAsync(days, branchId, cancellationToken));
    }
}
