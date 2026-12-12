using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using StudentFeeLedger.Api.Database;
using StudentFeeLedger.Api.Models.DTOs;
using StudentFeeLedger.Api.Models.Entities;
using StudentFeeLedger.Api.Repositories;

namespace StudentFeeLedger.Api.Services;

public sealed class PaymentService(
    AppDbContext dbContext,
    IPaymentRepository paymentRepository,
    IAdmissionRepository admissionRepository,
    IBranchRepository branchRepository,
    IAuditLogService auditLogService,
    IDistributedCache cache) : IPaymentService
{
    public async Task<PagedResponse<PaymentResponse>?> GetPageAsync(
        long admissionId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var admission = await admissionRepository.GetByIdAsync(
            admissionId,
            cancellationToken);
        if (admission is null)
        {
            return null;
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var skip = (page - 1) * pageSize;

        var payments = await paymentRepository.GetPageAsync(
            admissionId,
            skip,
            pageSize,
            cancellationToken);
        var totalCount = await paymentRepository.CountAsync(
            admissionId,
            cancellationToken);

        return new PagedResponse<PaymentResponse>(
            payments.Select(payment => Map(payment, admission)).ToList(),
            page,
            pageSize,
            totalCount);
    }

    public async Task<PaymentResponse?> GetByIdAsync(
        long paymentId,
        CancellationToken cancellationToken = default)
    {
        var payment = await paymentRepository.GetByIdAsync(
            paymentId,
            cancellationToken);
        return payment is null ? null : Map(payment, payment.Admission);
    }

    public async Task<PaymentResponse?> ReverseAsync(
        long paymentId,
        CreatePaymentReversalRequest request,
        CancellationToken cancellationToken = default)
    {
        var reason = request.Reason.Trim();
        if (reason.Length == 0)
        {
            throw new ArgumentException(
                "A reversal reason is required.",
                nameof(request));
        }

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Use the same admission lock as payment creation so a payment and a
        // reversal cannot calculate or mutate the same ledger concurrently.
        var paymentForLock = await paymentRepository.GetByIdAsync(
            paymentId,
            cancellationToken);
        if (paymentForLock is null)
        {
            return null;
        }

        await dbContext.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(hashtext({0}))",
            [$"student-fee-ledger:payment:{paymentForLock.AdmissionId}"],
            cancellationToken);

        // Re-read after acquiring the lock. This is important when another API
        // instance completed a reversal immediately before this request.
        var payment = await paymentRepository.GetByIdAsync(
            paymentId,
            cancellationToken);
        if (payment is null)
        {
            return null;
        }

        if (payment.PostedAt is null || !string.Equals(
                payment.Status,
                "Posted",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Only a posted payment can be reversed.");
        }

        if (payment.Reversal is not null)
        {
            throw new PaymentReversalConflictException(
                "This payment has already been reversed.");
        }

        var reversedAt = DateTimeOffset.UtcNow;
        var reversal = new PaymentReversal
        {
            ReversalCode = $"REV-{payment.PaymentCode}",
            PaymentId = payment.PaymentId,
            Amount = payment.Amount,
            Reason = reason,
            ReversedAt = reversedAt,
            Payment = payment
        };

        await paymentRepository.AddReversalAsync(reversal, cancellationToken);
        await auditLogService.RecordAsync(
            "Payment",
            payment.PaymentId,
            "Reversed",
            $"ReversalCode={reversal.ReversalCode};" +
            $"ReceiptNumber={payment.ReceiptNumber};Amount={reversal.Amount};" +
            $"BranchCode={payment.Branch.BranchCode};Reason={reason}",
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await InvalidateCollectionCacheAsync(
            payment.BranchId,
            BusinessTime.ToBusinessDate(reversedAt),
            cancellationToken);
        if (BusinessTime.ToBusinessDate(payment.ReceivedAt) !=
            BusinessTime.ToBusinessDate(reversedAt))
        {
            await InvalidateCollectionCacheAsync(
                payment.BranchId,
                BusinessTime.ToBusinessDate(payment.ReceivedAt),
                cancellationToken);
        }

        return Map(payment, payment.Admission);
    }

    public async Task<PaymentResponse?> CreateAsync(
        long admissionId,
        CreatePaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        var idempotencyKey = NormalizeKey(request.IdempotencyKey);
        var now = DateTimeOffset.UtcNow;
        var receivedAt = request.ReceivedAt ?? now;

        if (receivedAt > now)
        {
            throw new PaymentRejectedException(
                "Received date and time cannot be in the future.");
        }

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Serialize payments for one admission across API instances, and
        // serialize retries that reuse the same idempotency key.
        await dbContext.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(hashtext({0}))",
            [$"student-fee-ledger:payment:{admissionId}"],
            cancellationToken);
        if (idempotencyKey is not null)
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                "SELECT pg_advisory_xact_lock(hashtext({0}))",
                [$"student-fee-ledger:payment-idempotency:{idempotencyKey}"],
                cancellationToken);

            var existing = await paymentRepository.GetByIdempotencyKeyAsync(
                idempotencyKey,
                cancellationToken);
            if (existing is not null)
            {
                if (existing.AdmissionId != admissionId)
                {
                    throw new InvalidOperationException(
                        "This idempotency key was already used for another admission.");
                }

                return Map(existing, existing.Admission);
            }
        }

        var admission = await admissionRepository.GetByIdAsync(
            admissionId,
            cancellationToken);
        if (admission is null)
        {
            return null;
        }

        if (!admission.IsPosted)
        {
            throw new InvalidOperationException(
                "Payments can only be collected for a posted admission.");
        }

        if (admission.IsArchived)
        {
            throw new InvalidOperationException(
                "Archived admissions cannot receive payments.");
        }

        if (admission.BranchProgram.BranchId != request.BranchId)
        {
            throw new UnauthorizedAccessException(
                "Payments can only be collected for an admission in the selected branch.");
        }

        var branch = await branchRepository.GetByIdAsync(
            request.BranchId,
            cancellationToken)
            ?? throw new ArgumentException(
                "Collection branch was not found.",
                nameof(request));
        if (!branch.IsActive)
        {
            throw new ArgumentException(
                "Collection branch is inactive.",
                nameof(request));
        }

        var paid = AdmissionBalance.CalculatePaid(
            admission.Payments,
            admission.Refunds);
        var due = AdmissionBalance.CalculateDue(admission.TotalPayable, paid);
        if (due <= 0)
        {
            throw new PaymentRejectedException(
                "This admission has no outstanding due.");
        }

        if (request.Amount > due)
        {
            throw new PaymentRejectedException(
                $"Payment amount exceeds the outstanding due of {due} Tk.");
        }

        // Receipt numbers are branch-scoped, not date-scoped. The fixed key
        // preserves the existing counter table while keeping one continuous
        // seven-digit serial per branch.
        var receiptCounterKey = DateOnly.MinValue;
        var serial = await paymentRepository.AllocateReceiptSerialAsync(
            branch.BranchId,
            receiptCounterKey,
            cancellationToken);
        var receiptNumber = ReceiptNumberFormatter.Build(
            branch.BranchCode,
            serial);

        var payment = new Payment
        {
            PaymentCode = PaymentCodeFormatter.Build(receiptNumber),
            AdmissionId = admission.AdmissionId,
            BranchId = branch.BranchId,
            Branch = branch,
            ReceiptNumber = receiptNumber,
            Amount = request.Amount,
            ReceivedAt = receivedAt,
            PostedAt = now,
            Status = "Posted",
            IdempotencyKey = idempotencyKey
        };

        await paymentRepository.AddAsync(payment, cancellationToken);
        admission.Payments.Add(payment);

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.RecordAsync(
            "Payment",
            payment.PaymentId,
            "Posted",
            $"ReceiptNumber={receiptNumber};PaymentCode={payment.PaymentCode};" +
            $"AdmissionCode={admission.AdmissionCode};Amount={payment.Amount};" +
            $"BranchCode={branch.BranchCode}",
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await InvalidateCollectionCacheAsync(
            payment.BranchId,
            BusinessTime.ToBusinessDate(payment.ReceivedAt),
            cancellationToken);

        return Map(payment, admission);
    }

    private async Task InvalidateCollectionCacheAsync(
        int branchId,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        try
        {
            await cache.RemoveAsync(
                CollectionCacheKeys.For(branchId, date),
                cancellationToken);
        }
        catch
        {
            // Cache invalidation must not turn a committed financial operation
            // into a failed API response.
        }
    }

    private static string? NormalizeKey(string? idempotencyKey) =>
        string.IsNullOrWhiteSpace(idempotencyKey)
            ? null
            : idempotencyKey.Trim();

    private static PaymentResponse Map(Payment payment, Admission admission)
    {
        var paid = AdmissionBalance.CalculatePaid(
            admission.Payments,
            admission.Refunds);

        return new PaymentResponse(
            payment.PaymentId,
            payment.PaymentCode,
            admission.AdmissionId,
            AdmissionCodeResolver.Resolve(admission),
            admission.Student.StudentCode,
            admission.Student.StudentName,
            admission.Student.Mobile,
            payment.Branch.BranchId,
            payment.Branch.BranchCode,
            payment.Branch.BranchName,
            payment.Amount,
            payment.ReceiptNumber,
            payment.ReceivedAt,
            payment.PostedAt,
            payment.Status,
            payment.Reversal is not null,
            payment.Reversal?.Reason,
            payment.Reversal?.ReversedAt,
            admission.TotalPayable,
            paid,
            AdmissionBalance.CalculateDue(admission.TotalPayable, paid));
    }
}
