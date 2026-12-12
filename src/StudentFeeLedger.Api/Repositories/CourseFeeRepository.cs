using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Database;
using StudentFeeLedger.Api.Models.Entities;

namespace StudentFeeLedger.Api.Repositories;

public sealed class CourseFeeRepository(AppDbContext dbContext) : ICourseFeeRepository
{
    public async Task<IReadOnlyList<CourseFeeHistory>> GetHistoryAsync(
        int courseId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.CourseFeeHistory
            .AsNoTracking()
            .Include(x => x.Course)
            .Where(x => x.CourseId == courseId)
            .OrderByDescending(x => x.EffectiveFrom)
            .ToListAsync(cancellationToken);
    }

    public Task<CourseFeeHistory?> GetLatestAsync(
        int courseId,
        CancellationToken cancellationToken = default)
    {
        // Tracked on purpose: appending a fee closes the previous open interval.
        return dbContext.CourseFeeHistory
            .Where(x => x.CourseId == courseId)
            .OrderByDescending(x => x.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<CourseFeeHistory?> GetApplicableAsync(
        int courseId,
        DateTimeOffset at,
        CancellationToken cancellationToken = default)
    {
        return dbContext.CourseFeeHistory
            .AsNoTracking()
            .Include(x => x.Course)
            .Where(x =>
                x.CourseId == courseId &&
                x.EffectiveFrom <= at &&
                (x.EffectiveTo == null || x.EffectiveTo > at))
            .OrderByDescending(x => x.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddAsync(
        CourseFeeHistory feeHistory,
        CancellationToken cancellationToken = default)
    {
        await dbContext.CourseFeeHistory.AddAsync(feeHistory, cancellationToken);
    }
}
