using StudentFeeLedger.Api.Models.Entities;

namespace StudentFeeLedger.Api.Repositories;

public interface IStudentRepository
{
    Task<IReadOnlyList<Student>> GetPageAsync(
        int skip,
        int take,
        int? branchId = null,
        CancellationToken cancellationToken = default);

    Task<int> CountAsync(
        int? branchId = null,
        CancellationToken cancellationToken = default);

    Task<Student?> GetByIdAsync(
        long studentId,
        CancellationToken cancellationToken = default);

    Task<int?> GetHighestSerialAsync(
        string codePrefix,
        CancellationToken cancellationToken = default);

    Task<bool> MobileExistsAsync(
        string mobile,
        long? excludeStudentId = null,
        CancellationToken cancellationToken = default);

    Task AddAsync(Student student, CancellationToken cancellationToken = default);
}
