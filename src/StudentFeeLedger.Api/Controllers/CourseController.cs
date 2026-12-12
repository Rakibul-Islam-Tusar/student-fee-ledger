using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Models.DTOs;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/courses")]
public sealed class CourseController(ICourseService courseService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<CourseResponse>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        return Ok(await courseService.GetPageAsync(
            page,
            pageSize,
            includeInactive,
            cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CourseResponse>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var course = await courseService.GetByIdAsync(id, cancellationToken);
        return course is null ? NotFound() : Ok(course);
    }

    [HttpPost]
    public async Task<ActionResult<CourseResponse>> Create(
        CreateCourseRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var course = await courseService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = course.CourseId }, course);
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
    public async Task<ActionResult<CourseResponse>> Update(
        int id,
        UpdateCourseRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var course = await courseService.UpdateAsync(id, request, cancellationToken);
            return course is null ? NotFound() : Ok(course);
        }
        catch (ArgumentException exception)
        {
            return ValidationProblem(exception.Message);
        }
    }

    // Keep the assignment's PATCH shape available as well as the UI's PUT
    // endpoint. Both operations use the same validated update service.
    [HttpPatch("{id:int}")]
    public Task<ActionResult<CourseResponse>> Patch(
        int id,
        UpdateCourseRequest request,
        CancellationToken cancellationToken) =>
        Update(id, request, cancellationToken);

    [HttpPost("{id:int}/deactivate")]
    public async Task<ActionResult<CourseResponse>> Deactivate(
        int id,
        CancellationToken cancellationToken)
    {
        var course = await courseService.DeactivateAsync(id, cancellationToken);
        return course is null ? NotFound() : Ok(course);
    }

    [HttpPost("{id:int}/activate")]
    public async Task<ActionResult<CourseResponse>> Activate(
        int id,
        CancellationToken cancellationToken)
    {
        var course = await courseService.ActivateAsync(id, cancellationToken);
        return course is null ? NotFound() : Ok(course);
    }
}
