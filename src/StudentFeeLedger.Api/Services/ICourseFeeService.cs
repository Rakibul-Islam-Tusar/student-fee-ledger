using StudentFeeLedger.Api.Models.DTOs;

namespace StudentFeeLedger.Api.Services;

public interface ICourseFeeService
{
    Task<IReadOnlyList<CourseFeeResponse>?> GetHistoryAsync(
        int courseId,
        CancellationToken cancellationToken = default);

    Task<CurrentCourseFeeResponse?> GetCurrentAsync(
        int courseId,
        DateTimeOffset? at,
        CancellationToken cancellationToken = default);

    Task<CourseFeeResponse?> CreateAsync(
        int courseId,
        CreateCourseFeeRequest request,
        CancellationToken cancellationToken = default);
}
