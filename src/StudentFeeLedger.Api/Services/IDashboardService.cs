using StudentFeeLedger.Api.Models.DTOs;

namespace StudentFeeLedger.Api.Services;

public interface IDashboardService
{
    Task<DashboardResponse> GetAsync(
        int days = 7,
        int? branchId = null,
        CancellationToken cancellationToken = default);
}
