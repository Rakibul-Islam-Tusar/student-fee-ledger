using StudentFeeLedger.Api.Models.DTOs;

namespace StudentFeeLedger.Api.Services;

public interface ICollectionService
{
    Task<BranchCollectionResponse?> GetAsync(
        int branchId,
        DateOnly date,
        CancellationToken cancellationToken = default);
}
