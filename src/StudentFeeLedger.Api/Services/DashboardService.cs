using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Database;
using StudentFeeLedger.Api.Models.DTOs;

namespace StudentFeeLedger.Api.Services;

public sealed class DashboardService(AppDbContext dbContext) : IDashboardService
{
    public async Task<DashboardResponse> GetAsync(
        int days = 7,
        int? branchId = null,
        CancellationToken cancellationToken = default)
    {
        days = Math.Clamp(days, 1, 31);
        var today = BusinessTime.ToBusinessDate(DateTimeOffset.UtcNow);
        var firstDate = today.AddDays(-(days - 1));
        var startUtc = new DateTimeOffset(
            firstDate.ToDateTime(TimeOnly.MinValue),
            TimeSpan.Zero).AddHours(-6);
        var endUtc = new DateTimeOffset(
            today.AddDays(1).ToDateTime(TimeOnly.MinValue),
            TimeSpan.Zero).AddHours(-6);

        var activeStudentCount = await dbContext.Students
            .AsNoTracking()
            .CountAsync(x => !branchId.HasValue ||
                x.Admissions.Any(a =>
                    !a.IsArchived &&
                    a.BranchProgram.BranchId == branchId.Value), cancellationToken);
        var activeCourseCount = await dbContext.Courses
            .AsNoTracking()
            .CountAsync(x => x.IsActive &&
                (!branchId.HasValue ||
                 x.ProgramCourses.Any(pc => pc.Program.BranchPrograms.Any(bp =>
                     bp.BranchId == branchId.Value && bp.IsActive))), cancellationToken);
        var activeProgramCount = await dbContext.Programs
            .AsNoTracking()
            .CountAsync(x => x.IsActive &&
                (!branchId.HasValue ||
                 x.BranchPrograms.Any(bp =>
                     bp.BranchId == branchId.Value && bp.IsActive)), cancellationToken);

        var admissions = await dbContext.Admissions
            .AsNoTracking()
            .Include(x => x.Payments)
                .ThenInclude(x => x.Reversal)
            .Include(x => x.Refunds)
            .Where(x => !x.IsArchived &&
                (!branchId.HasValue ||
                 x.BranchProgram.BranchId == branchId.Value))
            .ToListAsync(cancellationToken);

        var activeAdmissions = admissions
            .Where(x => x.IsPosted)
            .ToList();
        var balances = activeAdmissions
            .Select(admission => new
            {
                Admission = admission,
                Paid = AdmissionBalance.CalculatePaid(
                    admission.Payments,
                    admission.Refunds),
            })
            .Select(x => new
            {
                x.Admission,
                Due = AdmissionBalance.CalculateDue(
                    x.Admission.TotalPayable,
                    x.Paid),
            })
            .ToList();

        var dailyPoints = Enumerable.Range(0, days)
            .Select(offset => firstDate.AddDays(offset))
            .Select(date =>
            {
                var admissionCount = admissions.Count(admission =>
                    BusinessTime.ToBusinessDate(admission.AdmissionDate) == date);
                var paymentAmount = admissions
                    .SelectMany(admission => admission.Payments)
                    .Where(payment =>
                        payment.PostedAt is not null &&
                        BusinessTime.ToBusinessDate(payment.ReceivedAt) == date)
                    .Sum(payment => payment.Amount);

                return new DashboardDailyPoint(date, admissionCount, paymentAmount);
            })
            .ToList();

        var todayPayments = activeAdmissions
            .SelectMany(admission => admission.Payments.Select(payment => new
            {
                Admission = admission,
                Payment = payment,
            }))
            .Where(x =>
                x.Payment.PostedAt is not null &&
                BusinessTime.ToBusinessDate(x.Payment.ReceivedAt) == today)
            .Select(x => new
            {
                x.Admission,
                Amount = x.Payment.Amount,
            })
            .ToList();

        var todayAdmissionCollection = todayPayments
            .Where(x => BusinessTime.ToBusinessDate(x.Admission.AdmissionDate) == today)
            .Sum(x => x.Amount);
        var todayPreviousDueCollection = todayPayments
            .Where(x => BusinessTime.ToBusinessDate(x.Admission.AdmissionDate) < today)
            .Sum(x => x.Amount);

        return new DashboardResponse(
            today,
            activeStudentCount,
            activeCourseCount,
            activeProgramCount,
            admissions.Count,
            balances.Count(x => x.Due > 0),
            balances.Count(x => x.Due == 0),
            balances.Sum(x => x.Due),
            todayAdmissionCollection,
            todayPreviousDueCollection,
            todayAdmissionCollection + todayPreviousDueCollection,
            dailyPoints);
    }
}
