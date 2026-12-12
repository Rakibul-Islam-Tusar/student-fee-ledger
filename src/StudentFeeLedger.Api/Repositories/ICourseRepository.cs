using StudentFeeLedger.Api.Models.Entities;

namespace StudentFeeLedger.Api.Repositories;

public interface ICourseRepository
{
    Task<IReadOnlyList<Course>> GetPageAsync(
        int skip,
        int take,
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<int> CountAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<Course?> GetByIdAsync(
        int courseId,
        CancellationToken cancellationToken = default);

    Task<int?> GetHighestSerialAsync(
        string codePrefix,
        CancellationToken cancellationToken = default);

    Task AddAsync(Course course, CancellationToken cancellationToken = default);
}
