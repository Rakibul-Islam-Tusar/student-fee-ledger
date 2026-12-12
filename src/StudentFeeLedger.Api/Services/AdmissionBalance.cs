using StudentFeeLedger.Api.Models.Entities;

namespace StudentFeeLedger.Api.Services;

/// <summary>
/// Derives admission financial totals from the approved posted ledger:
/// posted payments minus reversals minus refunds, never below zero.
/// </summary>
public static class AdmissionBalance
{
    public static long CalculatePaid(
        IEnumerable<Payment> payments,
        IEnumerable<Refund> refunds)
    {
        var postedPayments = payments
            .Where(x => x.PostedAt is not null)
            .Sum(x => x.Amount);
        var reversed = payments
            .Where(x => x.Reversal is not null)
            .Sum(x => x.Reversal!.Amount);
        var refunded = refunds.Sum(x => x.Amount);

        return Math.Max(0, postedPayments - reversed - refunded);
    }

    public static long CalculateDue(long totalPayable, long totalPaid) =>
        Math.Max(0, totalPayable - totalPaid);
}
