using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Models.DTOs;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/admissions/{admissionId:long}/payments")]
public sealed class AdmissionPaymentsController(IPaymentService paymentService)
    : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<PaymentResponse>>> GetAll(
        long admissionId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var payments = await paymentService.GetPageAsync(
            admissionId,
            page,
            pageSize,
            cancellationToken);
        return payments is null ? NotFound() : Ok(payments);
    }

    [HttpPost]
    public async Task<ActionResult<PaymentResponse>> Create(
        long admissionId,
        CreatePaymentRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var payment = await paymentService.CreateAsync(
                admissionId,
                request,
                cancellationToken);
            if (payment is null)
            {
                return NotFound();
            }

            return CreatedAtAction(
                nameof(PaymentsController.GetById),
                "Payments",
                new { id = payment.PaymentId },
                payment);
        }
        catch (PaymentRejectedException exception)
        {
            return UnprocessableEntity(new { message = exception.Message });
        }
        catch (ArgumentException exception)
        {
            return ValidationProblem(exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            return Forbid(exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }
}
