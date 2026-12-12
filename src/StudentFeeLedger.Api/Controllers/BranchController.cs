using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Models.DTOs;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/branches")]
public sealed class BranchController(IBranchService branchService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<BranchResponse>>> GetAll( [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        return Ok(await branchService.GetPageAsync(page, pageSize, includeInactive, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BranchResponse>> GetById( int id, CancellationToken cancellationToken)
    {
        var branch = await branchService.GetByIdAsync(id, cancellationToken);
        return branch is null ? NotFound() : Ok(branch);
    }

    [HttpPost]
    public async Task<ActionResult<BranchResponse>> Create( CreateBranchRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var branch = await branchService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = branch.BranchId }, branch);
        }
        catch (ArgumentException exception)
        {
            return ValidationProblem(exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<BranchResponse>> Update( int id, UpdateBranchRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var branch = await branchService.UpdateAsync(id, request, cancellationToken);
            return branch is null ? NotFound() : Ok(branch);
        }
        catch (ArgumentException exception)
        {
            return ValidationProblem(exception.Message);
        }
    }

    [HttpPost("{id:int}/deactivate")]
    public async Task<ActionResult<BranchResponse>> Deactivate( int id, CancellationToken cancellationToken)
    {
        var branch = await branchService.DeactivateAsync(id, cancellationToken);
        return branch is null ? NotFound() : Ok(branch);
    }

    [HttpPost("{id:int}/activate")]
    public async Task<ActionResult<BranchResponse>> Activate( int id, CancellationToken cancellationToken)
    {
        var branch = await branchService.ActivateAsync(id, cancellationToken);
        return branch is null ? NotFound() : Ok(branch);
    }
}
