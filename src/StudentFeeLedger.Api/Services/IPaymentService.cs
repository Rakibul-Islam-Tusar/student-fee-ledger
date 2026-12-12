using StudentFeeLedger.Api.Models.DTOs;

namespace StudentFeeLedger.Api.Services;

public interface IPaymentService
{
    Task<PagedResponse<PaymentResponse>?> GetPageAsync(
        long admissionId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<PaymentResponse?> GetByIdAsync(
        long paymentId,
        CancellationToken cancellationToken = default);

    Task<PaymentResponse?> ReverseAsync(
        long paymentId,
        CreatePaymentReversalRequest request,
        CancellationToken cancellationToken = default);

    Task<PaymentResponse?> CreateAsync(
        long admissionId,
        CreatePaymentRequest request,
        CancellationToken cancellationToken = default);
}
