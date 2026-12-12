using StudentFeeLedger.Api.Models.Entities;

namespace StudentFeeLedger.Api.Repositories;

public interface ICourseFeeRepository
{
    Task<IReadOnlyList<CourseFeeHistory>> GetHistoryAsync(
        int courseId,
        CancellationToken cancellationToken = default);

    Task<CourseFeeHistory?> GetLatestAsync(
        int courseId,
        CancellationToken cancellationToken = default);

    Task<CourseFeeHistory?> GetApplicableAsync(
        int courseId,
        DateTimeOffset at,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        CourseFeeHistory feeHistory,
        CancellationToken cancellationToken = default);
}
