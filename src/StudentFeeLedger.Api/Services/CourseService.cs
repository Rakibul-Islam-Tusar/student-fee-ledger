using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Database;
using StudentFeeLedger.Api.Models.DTOs;
using StudentFeeLedger.Api.Models.Entities;
using StudentFeeLedger.Api.Repositories;

namespace StudentFeeLedger.Api.Services;

public sealed class CourseService(
    AppDbContext dbContext,
    ICourseRepository courseRepository,
    IAuditLogService auditLogService) : ICourseService
{
    public async Task<CourseResponse> CreateAsync(
        CreateCourseRequest request,
        CancellationToken cancellationToken = default)
    {
        var courseName = request.CourseName.Trim();
        if (string.IsNullOrWhiteSpace(courseName))
        {
            throw new ArgumentException("Course name is required.", nameof(request));
        }

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var courseDate = BusinessTime.ToBusinessDate(DateTimeOffset.UtcNow);
        var codePrefix = CourseCodeFormatter.BuildPrefix(courseDate);

        // Serialize code allocation per day across API instances.
        await dbContext.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(hashtext({0}))",
            [$"student-fee-ledger:course-code:{codePrefix}"],
            cancellationToken);

        var highestSerial = await courseRepository.GetHighestSerialAsync(
            codePrefix,
            cancellationToken);

        var nextSerial = highestSerial is null
            ? CourseCodeFormatter.FirstSerial
            : highestSerial.Value + 1;
        if (nextSerial > CourseCodeFormatter.LastSerial)
        {
            throw new InvalidOperationException(
                "No available course code serial remains for this date.");
        }

        var course = new Course
        {
            CourseCode = CourseCodeFormatter.Build(courseDate, nextSerial),
            CourseName = courseName,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        await courseRepository.AddAsync(course, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.RecordAsync(
            nameof(Course),
            course.CourseId,
            "Created",
            $"CourseCode={course.CourseCode}",
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Map(course, DateTimeOffset.UtcNow);
    }

    public async Task<PagedResponse<CourseResponse>> GetPageAsync(
        int page,
        int pageSize,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var skip = (page - 1) * pageSize;
        var courses = await courseRepository.GetPageAsync(
            skip,
            pageSize,
            includeInactive,
            cancellationToken);
        var totalCount = await courseRepository.CountAsync(includeInactive, cancellationToken);
        var now = DateTimeOffset.UtcNow;

        return new PagedResponse<CourseResponse>(
            courses.Select(course => Map(course, now)).ToList(),
            page,
            pageSize,
            totalCount);
    }

    public async Task<CourseResponse?> GetByIdAsync(
        int courseId,
        CancellationToken cancellationToken = default)
    {
        var course = await courseRepository.GetByIdAsync(courseId, cancellationToken);
        return course is null ? null : Map(course, DateTimeOffset.UtcNow);
    }

    public async Task<CourseResponse?> UpdateAsync(
        int courseId,
        UpdateCourseRequest request,
        CancellationToken cancellationToken = default)
    {
        var courseName = request.CourseName.Trim();
        if (string.IsNullOrWhiteSpace(courseName))
        {
            throw new ArgumentException("Course name is required.", nameof(request));
        }

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var course = await courseRepository.GetByIdAsync(courseId, cancellationToken);
        if (course is null)
        {
            return null;
        }

        var oldName = course.CourseName;
        course.CourseName = courseName;
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.RecordAsync(
            nameof(Course),
            course.CourseId,
            "Updated",
            $"CourseCode={course.CourseCode};OldName={oldName};NewName={course.CourseName}",
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Map(course, DateTimeOffset.UtcNow);
    }

    public async Task<CourseResponse?> DeactivateAsync(
        int courseId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var course = await courseRepository.GetByIdAsync(courseId, cancellationToken);
        if (course is null)
        {
            return null;
        }

        if (course.IsActive)
        {
            course.IsActive = false;
            await dbContext.SaveChangesAsync(cancellationToken);
            await auditLogService.RecordAsync(
                nameof(Course),
                course.CourseId,
                "Deactivated",
                $"CourseCode={course.CourseCode}",
                cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return Map(course, DateTimeOffset.UtcNow);
    }

    public async Task<CourseResponse?> ActivateAsync(
        int courseId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var course = await courseRepository.GetByIdAsync(courseId, cancellationToken);
        if (course is null)
        {
            return null;
        }

        if (!course.IsActive)
        {
            course.IsActive = true;
            await dbContext.SaveChangesAsync(cancellationToken);
            await auditLogService.RecordAsync(
                nameof(Course),
                course.CourseId,
                "Activated",
                $"CourseCode={course.CourseCode}",
                cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return Map(course, DateTimeOffset.UtcNow);
    }

    private static CourseResponse Map(Course course, DateTimeOffset now) =>
        new(
            course.CourseId,
            course.CourseCode,
            course.CourseName,
            course.IsActive,
            course.ProgramCourses.Count,
            GetCurrentFeeAmount(course, now));

    private static long? GetCurrentFeeAmount(Course course, DateTimeOffset now) =>
        course.FeeHistory
            .Where(fee =>
                fee.EffectiveFrom <= now &&
                (fee.EffectiveTo == null || fee.EffectiveTo > now))
            .OrderByDescending(fee => fee.EffectiveFrom)
            .Select(fee => (long?)fee.FeeAmount)
            .FirstOrDefault();
}
