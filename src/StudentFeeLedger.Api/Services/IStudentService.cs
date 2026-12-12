using StudentFeeLedger.Api.Models.DTOs;

namespace StudentFeeLedger.Api.Services;

public interface IStudentService
{
    Task<StudentResponse> CreateAsync(
        CreateStudentRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<StudentResponse>> GetPageAsync(
        int page,
        int pageSize,
        int? branchId = null,
        CancellationToken cancellationToken = default);

    Task<StudentResponse?> GetByIdAsync(
        long studentId,
        CancellationToken cancellationToken = default);

    Task<StudentResponse?> UpdateAsync(
        long studentId,
        UpdateStudentRequest request,
        CancellationToken cancellationToken = default);
}
