using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Database;
using StudentFeeLedger.Api.Models.Entities;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Repositories;

public sealed class CourseRepository(AppDbContext dbContext) : ICourseRepository
{
    public async Task<IReadOnlyList<Course>> GetPageAsync(
        int skip,
        int take,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Courses
            .AsNoTracking()
            .Include(x => x.ProgramCourses)
            .Include(x => x.FeeHistory)
            .AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(x => x.IsActive);
        }

        return await query
            .OrderBy(x => x.CourseCode)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Courses.AsQueryable();
        if (!includeInactive)
        {
            query = query.Where(x => x.IsActive);
        }

        return query.CountAsync(cancellationToken);
    }

    public Task<Course?> GetByIdAsync(
        int courseId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Courses
            .Include(x => x.ProgramCourses)
            .Include(x => x.FeeHistory)
            .SingleOrDefaultAsync(x => x.CourseId == courseId, cancellationToken);
    }

    public async Task<int?> GetHighestSerialAsync(
        string codePrefix,
        CancellationToken cancellationToken = default)
    {
        var codes = await dbContext.Courses
            .Where(x => x.CourseCode.StartsWith(codePrefix))
            .Select(x => x.CourseCode)
            .ToListAsync(cancellationToken);

        return codes
            .Select(code => CourseCodeFormatter.ParseSerial(code, codePrefix))
            .Where(serial => serial.HasValue)
            .Select(serial => serial!.Value)
            .OrderByDescending(serial => serial)
            .FirstOrDefault();
    }

    public async Task AddAsync(
        Course course,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Courses.AddAsync(course, cancellationToken);
    }
}
