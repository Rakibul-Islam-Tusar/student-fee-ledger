using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Database;
using StudentFeeLedger.Api.Models.Entities;

namespace StudentFeeLedger.Api.Repositories;

public sealed class AdmissionRepository(AppDbContext dbContext) : IAdmissionRepository
{
    public async Task<IReadOnlyList<Admission>> GetPageAsync(
        int skip,
        int take,
        bool includeArchived,
        int? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Admissions
            .AsNoTracking()
            .Include(x => x.Student)
            .Include(x => x.BranchProgram).ThenInclude(x => x.Branch)
            .Include(x => x.BranchProgram).ThenInclude(x => x.Program)
            .Include(x => x.AdmissionCourses).ThenInclude(x => x.ProgramCourse).ThenInclude(x => x.Course)
            .Include(x => x.Payments).ThenInclude(x => x.Reversal)
            .Include(x => x.Refunds)
            .Include(x => x.CodeHistory)
            .AsQueryable();

        if (!includeArchived)
        {
            query = query.Where(x => !x.IsArchived);
        }
        if (branchId.HasValue)
        {
            query = query.Where(x => x.BranchProgram.BranchId == branchId.Value);
        }

        return await query
            .OrderByDescending(x => x.AdmissionDate)
            .ThenByDescending(x => x.AdmissionId)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountAsync(
        bool includeArchived,
        int? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Admissions.AsQueryable();
        if (!includeArchived)
        {
            query = query.Where(x => !x.IsArchived);
        }
        if (branchId.HasValue)
        {
            query = query.Where(x => x.BranchProgram.BranchId == branchId.Value);
        }

        return query.CountAsync(cancellationToken);
    }

    public Task<Admission?> GetByIdAsync(
        long admissionId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Admissions
            .Include(x => x.Student)
            .Include(x => x.BranchProgram).ThenInclude(x => x.Branch)
            .Include(x => x.BranchProgram).ThenInclude(x => x.Program)
            .Include(x => x.AdmissionCourses).ThenInclude(x => x.ProgramCourse).ThenInclude(x => x.Course)
            .Include(x => x.Payments).ThenInclude(x => x.Reversal)
            .Include(x => x.Refunds)
            .Include(x => x.CodeHistory)
            .SingleOrDefaultAsync(x => x.AdmissionId == admissionId, cancellationToken);
    }

    public Task<bool> ExistsAsync(
        long admissionId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Admissions
            .AnyAsync(x => x.AdmissionId == admissionId, cancellationToken);
    }

    public Task<int> CountReservedSeatsAsync(
        long branchProgramId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Admissions
            .CountAsync(
                x => x.BranchProgramId == branchProgramId && !x.IsArchived,
                cancellationToken);
    }

    public async Task<int> GetNextAdmissionCodeAsync(
        CancellationToken cancellationToken = default)
    {
        // Archived admissions are moved to a negative sentinel code, so only
        // active rows occupy the positive sequence. Reusing released codes
        // keeps the sequence gap-free.
        var usedCodes = await dbContext.Admissions
            .Where(x => !x.IsArchived && x.AdmissionCode > 0)
            .Select(x => x.AdmissionCode)
            .ToListAsync(cancellationToken);

        var used = usedCodes.ToHashSet();
        var next = 1;
        while (used.Contains(next))
        {
            next += 1;
        }

        return next;
    }

    public Task<bool> StudentHasActiveProgramAsync(
        long studentId,
        int programId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Admissions
            .AnyAsync(
                x => x.StudentId == studentId &&
                     !x.IsArchived &&
                     x.BranchProgram.ProgramId == programId,
                cancellationToken);
    }

    public Task<bool> StudentHasActiveCourseAsync(
        long studentId,
        int courseId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.AdmissionCourses
            .AnyAsync(
                x => x.Admission.StudentId == studentId &&
                     !x.Admission.IsArchived &&
                     x.ProgramCourse.CourseId == courseId,
                cancellationToken);
    }

    public async Task AddAsync(
        Admission admission,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Admissions.AddAsync(admission, cancellationToken);
    }

    public async Task AddCodeHistoryAsync(
        AdmissionCodeHistory history,
        CancellationToken cancellationToken = default)
    {
        await dbContext.AdmissionCodeHistory.AddAsync(history, cancellationToken);
    }

    public void RemoveAdmissionCourses(IEnumerable<AdmissionCourse> admissionCourses)
    {
        dbContext.AdmissionCourses.RemoveRange(admissionCourses);
    }
}
