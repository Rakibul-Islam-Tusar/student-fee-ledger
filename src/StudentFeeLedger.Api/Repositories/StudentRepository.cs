using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Database;
using StudentFeeLedger.Api.Models.Entities;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Repositories;

public sealed class StudentRepository(AppDbContext dbContext) : IStudentRepository
{
    public async Task<IReadOnlyList<Student>> GetPageAsync(
        int skip,
        int take,
        int? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Students
            .AsNoTracking()
            .Include(x => x.Admissions).ThenInclude(x => x.Payments).ThenInclude(x => x.Reversal)
            .Include(x => x.Admissions).ThenInclude(x => x.Refunds)
            .Include(x => x.Admissions).ThenInclude(x => x.BranchProgram).ThenInclude(x => x.Program)
            .Where(x => !branchId.HasValue ||
                x.Admissions.Any(a => !a.IsArchived &&
                    a.BranchProgram.BranchId == branchId.Value))
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.StudentId)
            .Skip(skip)
            .Take(take)
            .AsQueryable();
        return await query.ToListAsync(cancellationToken);
    }

    public Task<int> CountAsync(
        int? branchId = null,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Students.CountAsync(
            x => !branchId.HasValue ||
                x.Admissions.Any(a => !a.IsArchived &&
                    a.BranchProgram.BranchId == branchId.Value),
            cancellationToken);
    }

    public Task<Student?> GetByIdAsync(
        long studentId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Students
            .Include(x => x.Admissions).ThenInclude(x => x.Payments).ThenInclude(x => x.Reversal)
            .Include(x => x.Admissions).ThenInclude(x => x.Refunds)
            .Include(x => x.Admissions).ThenInclude(x => x.BranchProgram).ThenInclude(x => x.Program)
            .SingleOrDefaultAsync(x => x.StudentId == studentId, cancellationToken);
    }

    public async Task<int?> GetHighestSerialAsync(
        string codePrefix,
        CancellationToken cancellationToken = default)
    {
        var codes = await dbContext.Students
            .Where(x => x.StudentCode.StartsWith(codePrefix))
            .Select(x => x.StudentCode)
            .ToListAsync(cancellationToken);

        return codes
            .Select(code => StudentCodeFormatter.ParseSerial(code, codePrefix))
            .Where(serial => serial.HasValue)
            .Select(serial => serial!.Value)
            .OrderByDescending(serial => serial)
            .FirstOrDefault();
    }

    public Task<bool> MobileExistsAsync(
        string mobile,
        long? excludeStudentId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = mobile.Trim();
        return dbContext.Students
            .AnyAsync(
                x => x.Mobile == normalized &&
                     (excludeStudentId == null || x.StudentId != excludeStudentId),
                cancellationToken);
    }

    public async Task AddAsync(
        Student student,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Students.AddAsync(student, cancellationToken);
    }
}
