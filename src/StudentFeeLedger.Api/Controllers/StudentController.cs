using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Models.DTOs;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/students")]
public sealed class StudentController(IStudentService studentService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<StudentResponse>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] int? branchId = null,
        CancellationToken cancellationToken = default)
    {
        return Ok(await studentService.GetPageAsync(
            page,
            pageSize,
            branchId,
            cancellationToken));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<StudentResponse>> GetById(
        long id,
        CancellationToken cancellationToken)
    {
        var student = await studentService.GetByIdAsync(id, cancellationToken);
        return student is null ? NotFound() : Ok(student);
    }

    [HttpPost]
    public async Task<ActionResult<StudentResponse>> Create(
        CreateStudentRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var student = await studentService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(
                nameof(GetById),
                new { id = student.StudentId },
                student);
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

    [HttpPut("{id:long}")]
    public async Task<ActionResult<StudentResponse>> Update(
        long id,
        UpdateStudentRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var student = await studentService.UpdateAsync(
                id,
                request,
                cancellationToken);
            return student is null ? NotFound() : Ok(student);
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
