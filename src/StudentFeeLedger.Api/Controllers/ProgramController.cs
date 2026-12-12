using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Models.DTOs;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/programs")]
public sealed class ProgramController(IProgramService programService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<ProgramResponse>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        return Ok(await programService.GetPageAsync(
            page,
            pageSize,
            includeInactive,
            cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProgramResponse>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var program = await programService.GetByIdAsync(id, cancellationToken);
        return program is null ? NotFound() : Ok(program);
    }

    [HttpPost]
    public async Task<ActionResult<ProgramResponse>> Create(
        CreateProgramRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var program = await programService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = program.ProgramId }, program);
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
    public async Task<ActionResult<ProgramResponse>> Update(
        int id,
        UpdateProgramRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var program = await programService.UpdateAsync(id, request, cancellationToken);
            return program is null ? NotFound() : Ok(program);
        }
        catch (ArgumentException exception)
        {
            return ValidationProblem(exception.Message);
        }
    }

    [HttpPost("{id:int}/deactivate")]
    public async Task<ActionResult<ProgramResponse>> Deactivate(
        int id,
        CancellationToken cancellationToken)
    {
        var program = await programService.DeactivateAsync(id, cancellationToken);
        return program is null ? NotFound() : Ok(program);
    }

    [HttpPost("{id:int}/activate")]
    public async Task<ActionResult<ProgramResponse>> Activate(
        int id,
        CancellationToken cancellationToken)
    {
        var program = await programService.ActivateAsync(id, cancellationToken);
        return program is null ? NotFound() : Ok(program);
    }

    [HttpGet("{id:int}/branches")]
    public async Task<ActionResult<IReadOnlyList<ProgramBranchResponse>>> GetBranches(
        int id,
        CancellationToken cancellationToken)
    {
        var branches = await programService.GetBranchesAsync(id, cancellationToken);
        return branches is null ? NotFound() : Ok(branches);
    }

    [HttpPut("{id:int}/branches")]
    public async Task<ActionResult<IReadOnlyList<ProgramBranchResponse>>> SaveBranches(
        int id,
        SaveProgramBranchesRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var branches = await programService.SaveBranchesAsync(
                id,
                request,
                cancellationToken);
            return branches is null ? NotFound() : Ok(branches);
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

    [HttpGet("{id:int}/courses")]
    public async Task<ActionResult<IReadOnlyList<ProgramCourseResponse>>> GetCourses(
        int id,
        CancellationToken cancellationToken)
    {
        var courses = await programService.GetCoursesAsync(id, cancellationToken);
        return courses is null ? NotFound() : Ok(courses);
    }

    [HttpPut("{id:int}/courses")]
    public async Task<ActionResult<IReadOnlyList<ProgramCourseResponse>>> SaveCourses(
        int id,
        SaveProgramCoursesRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var courses = await programService.SaveCoursesAsync(
                id,
                request,
                cancellationToken);
            return courses is null ? NotFound() : Ok(courses);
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
}
