using StudentFeeLedger.Api.Models.DTOs;

namespace StudentFeeLedger.Api.Services;

public interface IAdmissionService
{
    Task<PagedResponse<AdmissionResponse>> GetPageAsync(
        int page,
        int pageSize,
        bool includeArchived,
        int? branchId = null,
        CancellationToken cancellationToken = default);

    Task<AdmissionResponse?> GetByIdAsync(
        long admissionId,
        CancellationToken cancellationToken = default);

    Task<AdmissionResponse> CreateAsync(
        CreateAdmissionRequest request,
        CancellationToken cancellationToken = default);

    Task<AdmissionResponse?> UpdateAsync(
        long admissionId,
        UpdateAdmissionRequest request,
        CancellationToken cancellationToken = default);

    Task<AdmissionResponse?> PostAsync(
        long admissionId,
        CancellationToken cancellationToken = default);

    Task<AdmissionResponse?> ArchiveAsync(
        long admissionId,
        CancellationToken cancellationToken = default);
}
