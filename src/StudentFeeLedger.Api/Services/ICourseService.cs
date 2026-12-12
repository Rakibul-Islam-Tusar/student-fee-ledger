using StudentFeeLedger.Api.Models.DTOs;

namespace StudentFeeLedger.Api.Services;

public interface ICourseService
{
    Task<CourseResponse> CreateAsync(
        CreateCourseRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<CourseResponse>> GetPageAsync(
        int page,
        int pageSize,
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<CourseResponse?> GetByIdAsync(
        int courseId,
        CancellationToken cancellationToken = default);

    Task<CourseResponse?> UpdateAsync(
        int courseId,
        UpdateCourseRequest request,
        CancellationToken cancellationToken = default);

    Task<CourseResponse?> DeactivateAsync(
        int courseId,
        CancellationToken cancellationToken = default);

    Task<CourseResponse?> ActivateAsync(
        int courseId,
        CancellationToken cancellationToken = default);
}
