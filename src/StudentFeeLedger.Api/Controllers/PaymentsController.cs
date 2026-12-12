using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Models.DTOs;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/payments")]
public sealed class PaymentsController(IPaymentService paymentService)
    : ControllerBase
{
    [HttpGet("{id:long}")]
    public async Task<ActionResult<PaymentResponse>> GetById(
        long id,
        CancellationToken cancellationToken)
    {
        var payment = await paymentService.GetByIdAsync(id, cancellationToken);
        return payment is null ? NotFound() : Ok(payment);
    }

    [HttpPost("{paymentId:long}/reversal")]
    public async Task<ActionResult<PaymentResponse>> Reverse(
        long paymentId,
        CreatePaymentReversalRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var payment = await paymentService.ReverseAsync(
                paymentId,
                request,
                cancellationToken);
            return payment is null ? NotFound() : Ok(payment);
        }
        catch (PaymentReversalConflictException exception)
        {
            return Conflict(new { message = exception.Message });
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
