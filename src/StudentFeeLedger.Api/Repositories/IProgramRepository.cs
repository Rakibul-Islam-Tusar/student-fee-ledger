using StudentFeeLedger.Api.Models.Entities;
using ProgramEntity = StudentFeeLedger.Api.Models.Entities.Program;

namespace StudentFeeLedger.Api.Repositories;

public interface IProgramRepository
{
    Task<IReadOnlyList<ProgramEntity>> GetPageAsync(
        int skip,
        int take,
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<int> CountAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<ProgramEntity?> GetByIdAsync(
        int programId,
        CancellationToken cancellationToken = default);

    Task<int?> GetHighestSerialAsync(
        string codePrefix,
        CancellationToken cancellationToken = default);

    Task<BranchProgram?> GetBranchProgramAsync(
        int programId,
        int branchId,
        CancellationToken cancellationToken = default);

    Task<ProgramCourse?> GetProgramCourseAsync(
        int programId,
        int courseId,
        CancellationToken cancellationToken = default);

    Task<bool> HasAdmissionsAsync(
        long branchProgramId,
        CancellationToken cancellationToken = default);

    Task<bool> HasAdmissionCoursesAsync(
        int programCourseId,
        CancellationToken cancellationToken = default);

    Task AddAsync(ProgramEntity program, CancellationToken cancellationToken = default);

    Task AddBranchProgramAsync(
        BranchProgram branchProgram,
        CancellationToken cancellationToken = default);

    void RemoveBranchProgram(BranchProgram branchProgram);

    Task AddProgramCourseAsync(
        ProgramCourse programCourse,
        CancellationToken cancellationToken = default);

    void RemoveProgramCourse(ProgramCourse programCourse);
}
