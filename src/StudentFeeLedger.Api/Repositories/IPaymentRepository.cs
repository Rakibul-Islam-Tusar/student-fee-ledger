using StudentFeeLedger.Api.Models.Entities;

namespace StudentFeeLedger.Api.Repositories;

public interface IPaymentRepository
{
    Task<IReadOnlyList<Payment>> GetPageAsync(
        long admissionId,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    Task<int> CountAsync(
        long admissionId,
        CancellationToken cancellationToken = default);

    Task<Payment?> GetByIdAsync(
        long paymentId,
        CancellationToken cancellationToken = default);

    Task<Payment?> GetByIdempotencyKeyAsync(
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically reserves the next receipt serial for the branch and payment
    /// date. The increment runs inside the caller's transaction, so a failed
    /// payment rolls the serial back and leaves no gap.
    /// </summary>
    Task<int> AllocateReceiptSerialAsync(
        int branchId,
        DateOnly paymentDate,
        CancellationToken cancellationToken = default);

    Task AddAsync(Payment payment, CancellationToken cancellationToken = default);

    Task AddReversalAsync(
        PaymentReversal reversal,
        CancellationToken cancellationToken = default);
}
