using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Database;
using StudentFeeLedger.Api.Models.Entities;
using StudentFeeLedger.Api.Services;
using ProgramEntity = StudentFeeLedger.Api.Models.Entities.Program;

namespace StudentFeeLedger.Api.Repositories;

public sealed class ProgramRepository(AppDbContext dbContext) : IProgramRepository
{
    public async Task<IReadOnlyList<ProgramEntity>> GetPageAsync(
        int skip,
        int take,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Programs
            .AsNoTracking()
            .Include(x => x.BranchPrograms)
            .ThenInclude(x => x.Branch)
            .Include(x => x.ProgramCourses)
            .ThenInclude(x => x.Course)
            .AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(x => x.IsActive);
        }

        return await query
            .OrderBy(x => x.ProgramCode)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Programs.AsQueryable();
        if (!includeInactive)
        {
            query = query.Where(x => x.IsActive);
        }

        return query.CountAsync(cancellationToken);
    }

    public Task<ProgramEntity?> GetByIdAsync(
        int programId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Programs
            .Include(x => x.BranchPrograms)
            .ThenInclude(x => x.Branch)
            .Include(x => x.ProgramCourses)
            .ThenInclude(x => x.Course)
            .SingleOrDefaultAsync(x => x.ProgramId == programId, cancellationToken);
    }

    public async Task<int?> GetHighestSerialAsync(
        string codePrefix,
        CancellationToken cancellationToken = default)
    {
        var codes = await dbContext.Programs
            .Where(x => x.ProgramCode.StartsWith(codePrefix))
            .Select(x => x.ProgramCode)
            .ToListAsync(cancellationToken);

        return codes
            .Select(code => ProgramCodeFormatter.ParseSerial(code, codePrefix))
            .Where(serial => serial.HasValue)
            .Select(serial => serial!.Value)
            .OrderByDescending(serial => serial)
            .FirstOrDefault();
    }

    public Task<BranchProgram?> GetBranchProgramAsync(
        int programId,
        int branchId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.BranchPrograms
            .Include(x => x.Branch)
            .SingleOrDefaultAsync(
                x => x.ProgramId == programId && x.BranchId == branchId,
                cancellationToken);
    }

    public Task<bool> HasAdmissionsAsync(
        long branchProgramId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Admissions
            .AnyAsync(x => x.BranchProgramId == branchProgramId, cancellationToken);
    }

    public Task<ProgramCourse?> GetProgramCourseAsync(
        int programId,
        int courseId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.ProgramCourses
            .Include(x => x.Course)
            .SingleOrDefaultAsync(
                x => x.ProgramId == programId && x.CourseId == courseId,
                cancellationToken);
    }

    public Task<bool> HasAdmissionCoursesAsync(
        int programCourseId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.AdmissionCourses
            .AnyAsync(x => x.ProgramCourseId == programCourseId, cancellationToken);
    }

    public async Task AddAsync(
        ProgramEntity program,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Programs.AddAsync(program, cancellationToken);
    }

    public async Task AddBranchProgramAsync(
        BranchProgram branchProgram,
        CancellationToken cancellationToken = default)
    {
        await dbContext.BranchPrograms.AddAsync(branchProgram, cancellationToken);
    }

    public void RemoveBranchProgram(BranchProgram branchProgram)
    {
        dbContext.BranchPrograms.Remove(branchProgram);
    }

    public async Task AddProgramCourseAsync(
        ProgramCourse programCourse,
        CancellationToken cancellationToken = default)
    {
        await dbContext.ProgramCourses.AddAsync(programCourse, cancellationToken);
    }

    public void RemoveProgramCourse(ProgramCourse programCourse)
    {
        dbContext.ProgramCourses.Remove(programCourse);
    }
}
