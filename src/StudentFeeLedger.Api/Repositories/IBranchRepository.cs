using StudentFeeLedger.Api.Models.Entities;

namespace StudentFeeLedger.Api.Repositories;

public interface IBranchRepository
{
    Task<IReadOnlyList<Branch>> GetPageAsync(
        int skip,
        int take,
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<int> CountAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<Branch?> GetByIdAsync(
        int branchId,
        CancellationToken cancellationToken = default);

    Task<int?> GetHighestCodeNumberAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Branch branch, CancellationToken cancellationToken = default);
}
