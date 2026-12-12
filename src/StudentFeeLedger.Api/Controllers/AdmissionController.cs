using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Models.DTOs;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/admissions")]
public sealed class AdmissionController(IAdmissionService admissionService)
    : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<AdmissionResponse>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool includeArchived = false,
        [FromQuery] int? branchId = null,
        CancellationToken cancellationToken = default)
    {
        return Ok(await admissionService.GetPageAsync(
            page,
            pageSize,
            includeArchived,
            branchId,
            cancellationToken));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<AdmissionResponse>> GetById(
        long id,
        CancellationToken cancellationToken)
    {
        var admission = await admissionService.GetByIdAsync(id, cancellationToken);
        return admission is null ? NotFound() : Ok(admission);
    }

    [HttpPost]
    public async Task<ActionResult<AdmissionResponse>> Create(
        CreateAdmissionRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var admission = await admissionService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(
                nameof(GetById),
                new { id = admission.AdmissionId },
                admission);
        }
        catch (ConfirmationRequiredException exception)
        {
            return Conflict(new
            {
                message = exception.Message,
                requiresConfirmation = true
            });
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
    public async Task<ActionResult<AdmissionResponse>> Update(
        long id,
        UpdateAdmissionRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var admission = await admissionService.UpdateAsync(
                id,
                request,
                cancellationToken);
            return admission is null ? NotFound() : Ok(admission);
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

    [HttpPost("{id:long}/post")]
    public async Task<ActionResult<AdmissionResponse>> Post(
        long id,
        CancellationToken cancellationToken)
    {
        try
        {
            var admission = await admissionService.PostAsync(id, cancellationToken);
            return admission is null ? NotFound() : Ok(admission);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpPost("{id:long}/archive")]
    public async Task<ActionResult<AdmissionResponse>> Archive(
        long id,
        CancellationToken cancellationToken)
    {
        try
        {
            var admission = await admissionService.ArchiveAsync(id, cancellationToken);
            return admission is null ? NotFound() : Ok(admission);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }
}
