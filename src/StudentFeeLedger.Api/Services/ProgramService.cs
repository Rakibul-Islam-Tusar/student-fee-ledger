using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Database;
using StudentFeeLedger.Api.Models.DTOs;
using StudentFeeLedger.Api.Models.Entities;
using StudentFeeLedger.Api.Repositories;
using ProgramEntity = StudentFeeLedger.Api.Models.Entities.Program;

namespace StudentFeeLedger.Api.Services;

public sealed class ProgramService(
    AppDbContext dbContext,
    IProgramRepository programRepository,
    IBranchRepository branchRepository,
    ICourseRepository courseRepository,
    IAuditLogService auditLogService) : IProgramService
{
    public async Task<ProgramResponse> CreateAsync(
        CreateProgramRequest request,
        CancellationToken cancellationToken = default)
    {
        var programName = request.ProgramName.Trim();
        if (string.IsNullOrWhiteSpace(programName))
        {
            throw new ArgumentException("Program name is required.", nameof(request));
        }

        var branch = await branchRepository.GetByIdAsync(request.BranchId, cancellationToken)
            ?? throw new ArgumentException("Selected branch was not found.", nameof(request));
        if (!branch.IsActive)
        {
            throw new ArgumentException("Selected branch is inactive.", nameof(request));
        }

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var programDate = BusinessTime.ToBusinessDate(DateTimeOffset.UtcNow);
        var codePrefix = ProgramCodeFormatter.BuildPrefix(branch.BranchCode, programDate);

        // Serialize code allocation per branch and day across API instances.
        await dbContext.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(hashtext({0}))",
            [$"student-fee-ledger:program-code:{codePrefix}"],
            cancellationToken);

        var highestSerial = await programRepository.GetHighestSerialAsync(
            codePrefix,
            cancellationToken);

        var nextSerial = highestSerial is null
            ? ProgramCodeFormatter.FirstSerial
            : highestSerial.Value + 1;
        if (nextSerial > ProgramCodeFormatter.LastSerial)
        {
            throw new InvalidOperationException(
                "No available program code serial remains for this branch and date.");
        }

        var program = new ProgramEntity
        {
            ProgramCode = ProgramCodeFormatter.Build(
                branch.BranchCode,
                programDate,
                nextSerial),
            ProgramName = programName,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        await programRepository.AddAsync(program, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await programRepository.AddBranchProgramAsync(
            new BranchProgram
            {
                BranchId = branch.BranchId,
                ProgramId = program.ProgramId,
                SeatCapacity = request.SeatCapacity,
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow
            },
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.RecordAsync(
            "Program",
            program.ProgramId,
            "Created",
            $"ProgramCode={program.ProgramCode};BranchCode={branch.BranchCode};SeatCapacity={request.SeatCapacity}",
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        program.BranchPrograms =
        [
            new BranchProgram
            {
                BranchId = branch.BranchId,
                ProgramId = program.ProgramId,
                SeatCapacity = request.SeatCapacity,
                IsActive = true,
                Branch = branch
            }
        ];

        return Map(program);
    }

    public async Task<PagedResponse<ProgramResponse>> GetPageAsync(
        int page,
        int pageSize,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var skip = (page - 1) * pageSize;
        var programs = await programRepository.GetPageAsync(
            skip,
            pageSize,
            includeInactive,
            cancellationToken);
        var totalCount = await programRepository.CountAsync(includeInactive, cancellationToken);

        return new PagedResponse<ProgramResponse>(
            programs.Select(Map).ToList(),
            page,
            pageSize,
            totalCount);
    }

    public async Task<ProgramResponse?> GetByIdAsync(
        int programId,
        CancellationToken cancellationToken = default)
    {
        var program = await programRepository.GetByIdAsync(programId, cancellationToken);
        return program is null ? null : Map(program);
    }

    public async Task<ProgramResponse?> UpdateAsync(
        int programId,
        UpdateProgramRequest request,
        CancellationToken cancellationToken = default)
    {
        var programName = request.ProgramName.Trim();
        if (string.IsNullOrWhiteSpace(programName))
        {
            throw new ArgumentException("Program name is required.", nameof(request));
        }

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var program = await programRepository.GetByIdAsync(programId, cancellationToken);
        if (program is null)
        {
            return null;
        }

        var oldName = program.ProgramName;
        program.ProgramName = programName;
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.RecordAsync(
            "Program",
            program.ProgramId,
            "Updated",
            $"ProgramCode={program.ProgramCode};OldName={oldName};NewName={program.ProgramName}",
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Map(program);
    }

    public async Task<ProgramResponse?> DeactivateAsync(
        int programId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var program = await programRepository.GetByIdAsync(programId, cancellationToken);
        if (program is null)
        {
            return null;
        }

        if (program.IsActive)
        {
            program.IsActive = false;
            await dbContext.SaveChangesAsync(cancellationToken);
            await auditLogService.RecordAsync(
                "Program",
                program.ProgramId,
                "Deactivated",
                $"ProgramCode={program.ProgramCode}",
                cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return Map(program);
    }

    public async Task<ProgramResponse?> ActivateAsync(
        int programId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var program = await programRepository.GetByIdAsync(programId, cancellationToken);
        if (program is null)
        {
            return null;
        }

        if (!program.IsActive)
        {
            program.IsActive = true;
            await dbContext.SaveChangesAsync(cancellationToken);
            await auditLogService.RecordAsync(
                "Program",
                program.ProgramId,
                "Activated",
                $"ProgramCode={program.ProgramCode}",
                cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return Map(program);
    }

    public async Task<IReadOnlyList<ProgramBranchResponse>?> GetBranchesAsync(
        int programId,
        CancellationToken cancellationToken = default)
    {
        var program = await programRepository.GetByIdAsync(programId, cancellationToken);
        if (program is null)
        {
            return null;
        }

        return program.BranchPrograms
            .OrderBy(x => x.Branch.BranchCode)
            .Select(MapBranch)
            .ToList();
    }

    public async Task<IReadOnlyList<ProgramBranchResponse>?> SaveBranchesAsync(
        int programId,
        SaveProgramBranchesRequest request,
        CancellationToken cancellationToken = default)
    {
        var assignments = request.Branches;
        var duplicatedBranchIds = assignments
            .GroupBy(x => x.BranchId)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();
        if (duplicatedBranchIds.Count > 0)
        {
            throw new ArgumentException(
                "The same branch cannot be assigned twice.",
                nameof(request));
        }

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var program = await programRepository.GetByIdAsync(programId, cancellationToken);
        if (program is null)
        {
            return null;
        }

        var existing = program.BranchPrograms.ToDictionary(x => x.BranchId);
        var requestedBranchIds = assignments.Select(x => x.BranchId).ToHashSet();

        foreach (var assignment in assignments)
        {
            if (existing.TryGetValue(assignment.BranchId, out var branchProgram))
            {
                branchProgram.SeatCapacity = assignment.SeatCapacity;
                branchProgram.IsActive = assignment.IsActive;
                continue;
            }

            var branch = await branchRepository.GetByIdAsync(
                assignment.BranchId,
                cancellationToken)
                ?? throw new ArgumentException(
                    $"Branch {assignment.BranchId} was not found.",
                    nameof(request));

            await programRepository.AddBranchProgramAsync(
                new BranchProgram
                {
                    BranchId = branch.BranchId,
                    ProgramId = program.ProgramId,
                    SeatCapacity = assignment.SeatCapacity,
                    IsActive = assignment.IsActive,
                    CreatedAt = DateTimeOffset.UtcNow
                },
                cancellationToken);
        }

        foreach (var branchProgram in existing.Values)
        {
            if (requestedBranchIds.Contains(branchProgram.BranchId))
            {
                continue;
            }

            var hasAdmissions = await programRepository.HasAdmissionsAsync(
                branchProgram.BranchProgramId,
                cancellationToken);
            if (hasAdmissions)
            {
                throw new InvalidOperationException(
                    $"Branch {branchProgram.Branch.BranchCode} cannot be removed because admissions already use it.");
            }

            programRepository.RemoveBranchProgram(branchProgram);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.RecordAsync(
            "Program",
            program.ProgramId,
            "BranchesUpdated",
            $"ProgramCode={program.ProgramCode};Branches={string.Join(',', requestedBranchIds.Order())}",
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var saved = await programRepository.GetByIdAsync(programId, cancellationToken);
        return saved!.BranchPrograms
            .OrderBy(x => x.Branch.BranchCode)
            .Select(MapBranch)
            .ToList();
    }

    private static ProgramBranchResponse MapBranch(BranchProgram branchProgram) =>
        new(
            branchProgram.BranchProgramId,
            branchProgram.BranchId,
            branchProgram.Branch.BranchCode,
            branchProgram.Branch.BranchName,
            branchProgram.SeatCapacity,
            branchProgram.IsActive);

    public async Task<IReadOnlyList<ProgramCourseResponse>?> GetCoursesAsync(
        int programId,
        CancellationToken cancellationToken = default)
    {
        var program = await programRepository.GetByIdAsync(programId, cancellationToken);
        if (program is null)
        {
            return null;
        }

        return program.ProgramCourses
            .OrderBy(x => x.Course.CourseCode)
            .Select(MapCourse)
            .ToList();
    }

    public async Task<IReadOnlyList<ProgramCourseResponse>?> SaveCoursesAsync(
        int programId,
        SaveProgramCoursesRequest request,
        CancellationToken cancellationToken = default)
    {
        var assignments = request.Courses;
        var duplicatedCourseIds = assignments
            .GroupBy(x => x.CourseId)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();
        if (duplicatedCourseIds.Count > 0)
        {
            throw new ArgumentException(
                "The same course cannot be assigned twice.",
                nameof(request));
        }

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var program = await programRepository.GetByIdAsync(programId, cancellationToken);
        if (program is null)
        {
            return null;
        }

        var existing = program.ProgramCourses.ToDictionary(x => x.CourseId);
        var requestedCourseIds = assignments.Select(x => x.CourseId).ToHashSet();

        foreach (var assignment in assignments)
        {
            if (existing.TryGetValue(assignment.CourseId, out var programCourse))
            {
                programCourse.IsActive = assignment.IsActive;
                continue;
            }

            var course = await courseRepository.GetByIdAsync(
                assignment.CourseId,
                cancellationToken)
                ?? throw new ArgumentException(
                    $"Course {assignment.CourseId} was not found.",
                    nameof(request));

            await programRepository.AddProgramCourseAsync(
                new ProgramCourse
                {
                    ProgramId = program.ProgramId,
                    CourseId = course.CourseId,
                    IsActive = assignment.IsActive,
                    Program = program,
                    Course = course
                },
                cancellationToken);
        }

        foreach (var programCourse in existing.Values)
        {
            if (requestedCourseIds.Contains(programCourse.CourseId))
            {
                continue;
            }

            var hasAdmissions = await programRepository.HasAdmissionCoursesAsync(
                programCourse.ProgramCourseId,
                cancellationToken);
            if (hasAdmissions)
            {
                throw new InvalidOperationException(
                    $"Course {programCourse.Course.CourseCode} cannot be removed because admissions already use it.");
            }

            programRepository.RemoveProgramCourse(programCourse);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.RecordAsync(
            "Program",
            program.ProgramId,
            "CoursesUpdated",
            $"ProgramCode={program.ProgramCode};Courses={string.Join(',', requestedCourseIds.Order())}",
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var saved = await programRepository.GetByIdAsync(programId, cancellationToken);
        return saved!.ProgramCourses
            .OrderBy(x => x.Course.CourseCode)
            .Select(MapCourse)
            .ToList();
    }

    private static ProgramCourseResponse MapCourse(ProgramCourse programCourse) =>
        new(
            programCourse.ProgramCourseId,
            programCourse.CourseId,
            programCourse.Course.CourseCode,
            programCourse.Course.CourseName,
            programCourse.IsActive);

    private static ProgramResponse Map(ProgramEntity program)
    {
        var primary = program.BranchPrograms
            .OrderBy(x => x.BranchProgramId)
            .FirstOrDefault();

        return new ProgramResponse(
            program.ProgramId,
            program.ProgramCode,
            program.ProgramName,
            program.IsActive,
            primary?.BranchId,
            primary?.Branch.BranchCode,
            primary?.Branch.BranchName,
            primary?.SeatCapacity ?? 0,
            program.BranchPrograms.Sum(x => x.SeatCapacity),
            program.BranchPrograms.Count,
            program.ProgramCourses.Count);
    }
}
