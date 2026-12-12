using StudentFeeLedger.Api.Models.Entities;

namespace StudentFeeLedger.Api.Repositories;

public interface IAdmissionRepository
{
    Task<IReadOnlyList<Admission>> GetPageAsync(
        int skip,
        int take,
        bool includeArchived,
        int? branchId = null,
        CancellationToken cancellationToken = default);

    Task<int> CountAsync(
        bool includeArchived,
        int? branchId = null,
        CancellationToken cancellationToken = default);

    Task<Admission?> GetByIdAsync(
        long admissionId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        long admissionId,
        CancellationToken cancellationToken = default);

    Task<int> CountReservedSeatsAsync(
        long branchProgramId,
        CancellationToken cancellationToken = default);

    Task<int> GetNextAdmissionCodeAsync(CancellationToken cancellationToken = default);

    Task<bool> StudentHasActiveProgramAsync(
        long studentId,
        int programId,
        CancellationToken cancellationToken = default);

    Task<bool> StudentHasActiveCourseAsync(
        long studentId,
        int courseId,
        CancellationToken cancellationToken = default);

    Task AddAsync(Admission admission, CancellationToken cancellationToken = default);

    Task AddCodeHistoryAsync(
        AdmissionCodeHistory history,
        CancellationToken cancellationToken = default);

    void RemoveAdmissionCourses(IEnumerable<AdmissionCourse> admissionCourses);
}
