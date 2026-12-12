using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Database;
using StudentFeeLedger.Api.Models.Entities;

namespace StudentFeeLedger.Api.Repositories;

public sealed class PaymentRepository(AppDbContext dbContext) : IPaymentRepository
{
    public async Task<IReadOnlyList<Payment>> GetPageAsync(
        long admissionId,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Payments
            .AsNoTracking()
            .Include(x => x.Branch)
            .Include(x => x.Reversal)
            .Where(x => x.AdmissionId == admissionId)
            .OrderByDescending(x => x.ReceivedAt)
            .ThenByDescending(x => x.PaymentId)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountAsync(
        long admissionId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Payments
            .CountAsync(x => x.AdmissionId == admissionId, cancellationToken);
    }

    public Task<Payment?> GetByIdAsync(
        long paymentId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Payments
            .Include(x => x.Branch)
            .Include(x => x.Reversal)
            .Include(x => x.Admission).ThenInclude(x => x.Student)
            .Include(x => x.Admission).ThenInclude(x => x.Payments).ThenInclude(x => x.Reversal)
            .Include(x => x.Admission).ThenInclude(x => x.Refunds)
            .Include(x => x.Admission).ThenInclude(x => x.CodeHistory)
            .SingleOrDefaultAsync(x => x.PaymentId == paymentId, cancellationToken);
    }

    public Task<Payment?> GetByIdempotencyKeyAsync(
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Payments
            .Include(x => x.Branch)
            .Include(x => x.Reversal)
            .Include(x => x.Admission).ThenInclude(x => x.Student)
            .Include(x => x.Admission).ThenInclude(x => x.Payments).ThenInclude(x => x.Reversal)
            .Include(x => x.Admission).ThenInclude(x => x.Refunds)
            .Include(x => x.Admission).ThenInclude(x => x.CodeHistory)
            .SingleOrDefaultAsync(
                x => x.IdempotencyKey == idempotencyKey,
                cancellationToken);
    }

    public async Task<int> AllocateReceiptSerialAsync(
        int branchId,
        DateOnly paymentDate,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO "ReceiptCounters" ("BranchId", "PaymentDate", "LastSerial")
            VALUES ({branchId}, {paymentDate}, 0)
            ON CONFLICT ("BranchId", "PaymentDate") DO NOTHING
            """,
            cancellationToken);

        var serials = await dbContext.Database
            .SqlQuery<int>(
                $"""
                UPDATE "ReceiptCounters"
                SET "LastSerial" = "LastSerial" + 1
                WHERE "BranchId" = {branchId} AND "PaymentDate" = {paymentDate}
                RETURNING "LastSerial" AS "Value"
                """)
            .ToListAsync(cancellationToken);

        return serials.Single();
    }

    public async Task AddAsync(
        Payment payment,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Payments.AddAsync(payment, cancellationToken);
    }

    public async Task AddReversalAsync(
        PaymentReversal reversal,
        CancellationToken cancellationToken = default)
    {
        await dbContext.PaymentReversals.AddAsync(reversal, cancellationToken);
    }
}
