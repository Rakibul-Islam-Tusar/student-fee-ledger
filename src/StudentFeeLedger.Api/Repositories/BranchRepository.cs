using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Database;
using StudentFeeLedger.Api.Models.Entities;

namespace StudentFeeLedger.Api.Repositories;

public sealed class BranchRepository(AppDbContext dbContext) : IBranchRepository
{
    public async Task<IReadOnlyList<Branch>> GetPageAsync(
        int skip,
        int take,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Branches.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(x => x.IsActive);
        }

        return await query
            .OrderBy(x => x.BranchCode)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Branches.AsQueryable();
        if (!includeInactive)
        {
            query = query.Where(x => x.IsActive);
        }

        return query.CountAsync(cancellationToken);
    }

    public Task<Branch?> GetByIdAsync(
        int branchId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Branches
            .SingleOrDefaultAsync(x => x.BranchId == branchId, cancellationToken);
    }

    public async Task<int?> GetHighestCodeNumberAsync(
        CancellationToken cancellationToken = default)
    {
        var codes = await dbContext.Branches
            .Select(x => x.BranchCode)
            .ToListAsync(cancellationToken);

        return codes
            .Select(code => int.TryParse(code, out var number) ? number : (int?)null)
            .Where(number => number.HasValue)
            .Select(number => number!.Value)
            .OrderByDescending(number => number)
            .FirstOrDefault();
    }

    public async Task AddAsync(
        Branch branch,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Branches.AddAsync(branch, cancellationToken);
    }
}
