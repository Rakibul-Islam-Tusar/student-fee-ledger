using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;
using StudentFeeLedger.Api.Database;
using StudentFeeLedger.Api.Models.DTOs;

namespace StudentFeeLedger.Api.Services;

public sealed class CollectionService(
    AppDbContext dbContext,
    IDistributedCache cache) : ICollectionService
{
    public async Task<BranchCollectionResponse?> GetAsync(
        int branchId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = CollectionCacheKeys.For(branchId, date);
        var cached = await cache.GetStringAsync(cacheKey, cancellationToken);
        if (!string.IsNullOrWhiteSpace(cached))
        {
            return JsonSerializer.Deserialize<BranchCollectionResponse>(cached);
        }

        var branch = await dbContext.Branches
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.BranchId == branchId, cancellationToken);
        if (branch is null)
        {
            return null;
        }

        var (startUtc, endUtc) = GetUtcRange(date);
        var payments = await dbContext.Payments
            .AsNoTracking()
            .Include(x => x.Admission).ThenInclude(x => x.Student)
            .Include(x => x.Reversal)
            .Where(x =>
                x.BranchId == branchId &&
                x.PostedAt != null &&
                x.ReceivedAt >= startUtc &&
                x.ReceivedAt < endUtc)
            .OrderBy(x => x.ReceivedAt)
            .ThenBy(x => x.PaymentId)
            .ToListAsync(cancellationToken);

        var reversals = await dbContext.PaymentReversals
            .AsNoTracking()
            .Include(x => x.Payment)
            .Where(x =>
                x.Payment.BranchId == branchId &&
                x.ReversedAt >= startUtc &&
                x.ReversedAt < endUtc)
            .OrderBy(x => x.ReversedAt)
            .ThenBy(x => x.ReversalId)
            .ToListAsync(cancellationToken);

        var gross = payments.Sum(x => x.Amount);
        var reversalTotal = reversals.Sum(x => x.Amount);

        var report = new BranchCollectionResponse(
            branch.BranchId,
            branch.BranchCode,
            branch.BranchName,
            date,
            gross,
            reversalTotal,
            gross - reversalTotal,
            payments.Select(x => new CollectionPaymentResponse(
                x.PaymentId,
                x.PaymentCode,
                x.ReceiptNumber,
                x.AdmissionId,
                x.Admission.AdmissionCode,
                x.Admission.Student.StudentCode,
                x.Admission.Student.StudentName,
                x.Amount,
                x.ReceivedAt)).ToList(),
            reversals.Select(x => new CollectionReversalResponse(
                x.ReversalId,
                x.ReversalCode,
                x.PaymentId,
                x.Payment.PaymentCode,
                x.Payment.ReceiptNumber,
                x.Amount,
                x.Reason,
                x.ReversedAt)).ToList());

        await cache.SetStringAsync(
            cacheKey,
            JsonSerializer.Serialize(report),
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
            },
            cancellationToken);

        return report;
    }

    private static (DateTimeOffset Start, DateTimeOffset End) GetUtcRange(
        DateOnly date)
    {
        var offset = TimeSpan.FromHours(6);
        var start = new DateTimeOffset(
            date.ToDateTime(TimeOnly.MinValue),
            offset);
        return (start.ToUniversalTime(), start.AddDays(1).ToUniversalTime());
    }
}
