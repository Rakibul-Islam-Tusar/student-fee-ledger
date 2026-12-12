using StudentFeeLedger.Api.Models.DTOs;

namespace StudentFeeLedger.Api.Services;

public interface IBranchService
{
    Task<BranchResponse> CreateAsync(
        CreateBranchRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<BranchResponse>> GetPageAsync(
        int page,
        int pageSize,
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<BranchResponse?> GetByIdAsync(
        int branchId,
        CancellationToken cancellationToken = default);

    Task<BranchResponse?> UpdateAsync(
        int branchId,
        UpdateBranchRequest request,
        CancellationToken cancellationToken = default);

    Task<BranchResponse?> DeactivateAsync(
        int branchId,
        CancellationToken cancellationToken = default);

    Task<BranchResponse?> ActivateAsync(
        int branchId,
        CancellationToken cancellationToken = default);
}
