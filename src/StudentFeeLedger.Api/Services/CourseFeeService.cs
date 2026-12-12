using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Database;
using StudentFeeLedger.Api.Models.DTOs;
using StudentFeeLedger.Api.Models.Entities;
using StudentFeeLedger.Api.Repositories;

namespace StudentFeeLedger.Api.Services;

public sealed class CourseFeeService(
    AppDbContext dbContext,
    ICourseRepository courseRepository,
    ICourseFeeRepository courseFeeRepository,
    IAuditLogService auditLogService) : ICourseFeeService
{
    public async Task<IReadOnlyList<CourseFeeResponse>?> GetHistoryAsync(
        int courseId,
        CancellationToken cancellationToken = default)
    {
        var course = await courseRepository.GetByIdAsync(courseId, cancellationToken);
        if (course is null)
        {
            return null;
        }

        var history = await courseFeeRepository.GetHistoryAsync(courseId, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        return history.Select(fee => Map(fee, now)).ToList();
    }

    public async Task<CurrentCourseFeeResponse?> GetCurrentAsync(
        int courseId,
        DateTimeOffset? at,
        CancellationToken cancellationToken = default)
    {
        var course = await courseRepository.GetByIdAsync(courseId, cancellationToken);
        if (course is null)
        {
            return null;
        }

        var applicable = await courseFeeRepository.GetApplicableAsync(
            courseId,
            at ?? DateTimeOffset.UtcNow,
            cancellationToken);

        return new CurrentCourseFeeResponse(
            course.CourseId,
            applicable?.CourseFeeHistoryId,
            applicable?.FeeAmount,
            applicable?.EffectiveFrom,
            applicable?.EffectiveTo);
    }

    public async Task<CourseFeeResponse?> CreateAsync(
        int courseId,
        CreateCourseFeeRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.FeeAmount < 0)
        {
            throw new ArgumentException("Fee amount cannot be negative.", nameof(request));
        }

        if (request.EffectiveFrom == default)
        {
            throw new ArgumentException(
                "Effective date and time is required.",
                nameof(request));
        }

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Serialize fee appends per course so two operators cannot create
        // overlapping effective intervals.
        await dbContext.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(hashtext({0}))",
            [$"student-fee-ledger:course-fee:{courseId}"],
            cancellationToken);

        var course = await courseRepository.GetByIdAsync(courseId, cancellationToken);
        if (course is null)
        {
            return null;
        }

        if (!course.IsActive)
        {
            throw new InvalidOperationException(
                "Inactive courses cannot receive a new fee.");
        }

        var latest = await courseFeeRepository.GetLatestAsync(courseId, cancellationToken);
        CourseFeePolicy.EnsureAppendable(latest?.EffectiveFrom, request.EffectiveFrom);

        if (latest is not null && latest.EffectiveTo is null)
        {
            latest.EffectiveTo = request.EffectiveFrom;
        }

        var feeHistory = new CourseFeeHistory
        {
            CourseId = course.CourseId,
            FeeAmount = request.FeeAmount,
            EffectiveFrom = request.EffectiveFrom,
            Course = course
        };

        await courseFeeRepository.AddAsync(feeHistory, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.RecordAsync(
            nameof(CourseFeeHistory),
            feeHistory.CourseFeeHistoryId,
            "Added",
            $"CourseCode={course.CourseCode};FeeAmount={feeHistory.FeeAmount};" +
            $"EffectiveFrom={feeHistory.EffectiveFrom:O}",
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Map(feeHistory, DateTimeOffset.UtcNow);
    }

    private static CourseFeeResponse Map(
        CourseFeeHistory feeHistory,
        DateTimeOffset now) =>
        new(
            feeHistory.CourseFeeHistoryId,
            feeHistory.CourseId,
            feeHistory.Course.CourseCode,
            feeHistory.Course.CourseName,
            feeHistory.FeeAmount,
            feeHistory.EffectiveFrom,
            feeHistory.EffectiveTo,
            CourseFeePolicy.GetStatus(
                feeHistory.EffectiveFrom,
                feeHistory.EffectiveTo,
                now));
}
