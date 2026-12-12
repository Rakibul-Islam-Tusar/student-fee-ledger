using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Models.DTOs;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/courses/{courseId:int}/fees")]
public sealed class CourseFeeController(ICourseFeeService courseFeeService)
    : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CourseFeeResponse>>> GetHistory(
        int courseId,
        CancellationToken cancellationToken)
    {
        var history = await courseFeeService.GetHistoryAsync(courseId, cancellationToken);
        return history is null ? NotFound() : Ok(history);
    }

    [HttpGet("current")]
    public async Task<ActionResult<CurrentCourseFeeResponse>> GetCurrent(
        int courseId,
        [FromQuery] DateTimeOffset? at,
        CancellationToken cancellationToken)
    {
        var current = await courseFeeService.GetCurrentAsync(courseId, at, cancellationToken);
        return current is null ? NotFound() : Ok(current);
    }

    [HttpPost]
    public async Task<ActionResult<CourseFeeResponse>> Create(
        int courseId,
        CreateCourseFeeRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var fee = await courseFeeService.CreateAsync(courseId, request, cancellationToken);
            return fee is null
                ? NotFound()
                : CreatedAtAction(nameof(GetHistory), new { courseId }, fee);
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
