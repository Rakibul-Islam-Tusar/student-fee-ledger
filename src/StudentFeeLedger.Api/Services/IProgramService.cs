using StudentFeeLedger.Api.Models.DTOs;

namespace StudentFeeLedger.Api.Services;

public interface IProgramService
{
    Task<ProgramResponse> CreateAsync(
        CreateProgramRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<ProgramResponse>> GetPageAsync(
        int page,
        int pageSize,
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<ProgramResponse?> GetByIdAsync(
        int programId,
        CancellationToken cancellationToken = default);

    Task<ProgramResponse?> UpdateAsync(
        int programId,
        UpdateProgramRequest request,
        CancellationToken cancellationToken = default);

    Task<ProgramResponse?> DeactivateAsync(
        int programId,
        CancellationToken cancellationToken = default);

    Task<ProgramResponse?> ActivateAsync(
        int programId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProgramBranchResponse>?> GetBranchesAsync(
        int programId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProgramBranchResponse>?> SaveBranchesAsync(
        int programId,
        SaveProgramBranchesRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProgramCourseResponse>?> GetCoursesAsync(
        int programId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProgramCourseResponse>?> SaveCoursesAsync(
        int programId,
        SaveProgramCoursesRequest request,
        CancellationToken cancellationToken = default);
}
