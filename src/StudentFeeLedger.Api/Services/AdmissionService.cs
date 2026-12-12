using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Database;
using StudentFeeLedger.Api.Models.DTOs;
using StudentFeeLedger.Api.Models.Entities;
using StudentFeeLedger.Api.Repositories;

namespace StudentFeeLedger.Api.Services;

public sealed class AdmissionService(
    AppDbContext dbContext,
    IAdmissionRepository admissionRepository,
    IStudentRepository studentRepository,
    IBranchRepository branchRepository,
    IProgramRepository programRepository,
    ICourseFeeRepository courseFeeRepository,
    IAuditLogService auditLogService) : IAdmissionService
{
    public async Task<PagedResponse<AdmissionResponse>> GetPageAsync(
        int page,
        int pageSize,
        bool includeArchived,
        int? branchId = null,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var skip = (page - 1) * pageSize;
        var admissions = await admissionRepository.GetPageAsync(
            skip,
            pageSize,
            includeArchived,
            branchId,
            cancellationToken);
        var totalCount = await admissionRepository.CountAsync(
            includeArchived,
            branchId,
            cancellationToken);

        return new PagedResponse<AdmissionResponse>(
            admissions.Select(Map).ToList(),
            page,
            pageSize,
            totalCount);
    }

    public async Task<AdmissionResponse?> GetByIdAsync(
        long admissionId,
        CancellationToken cancellationToken = default)
    {
        var admission = await admissionRepository.GetByIdAsync(
            admissionId,
            cancellationToken);
        return admission is null ? null : Map(admission);
    }

    public async Task<AdmissionResponse> CreateAsync(
        CreateAdmissionRequest request,
        CancellationToken cancellationToken = default)
    {
        var selections = NormalizeSelections(request.Courses);

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var student = await studentRepository.GetByIdAsync(
            request.StudentId,
            cancellationToken)
            ?? throw new ArgumentException("Selected student was not found.", nameof(request));

        var branch = await branchRepository.GetByIdAsync(
            request.BranchId,
            cancellationToken)
            ?? throw new ArgumentException("Selected branch was not found.", nameof(request));
        if (!branch.IsActive)
        {
            throw new ArgumentException("Selected branch is inactive.", nameof(request));
        }

        var program = await programRepository.GetByIdAsync(
            request.ProgramId,
            cancellationToken)
            ?? throw new ArgumentException("Selected program was not found.", nameof(request));
        if (!program.IsActive)
        {
            throw new ArgumentException("Selected program is inactive.", nameof(request));
        }

        var branchProgram = await programRepository.GetBranchProgramAsync(
            program.ProgramId,
            branch.BranchId,
            cancellationToken)
            ?? throw new ArgumentException(
                $"Program {program.ProgramCode} is not offered at branch {branch.BranchCode}.",
                nameof(request));
        if (!branchProgram.IsActive)
        {
            throw new ArgumentException(
                $"Program {program.ProgramCode} is inactive at branch {branch.BranchCode}.",
                nameof(request));
        }

        var now = DateTimeOffset.UtcNow;
        var pricedCourses = await PriceCoursesAsync(
            program.ProgramId,
            selections,
            now,
            cancellationToken);

        // Serialize seat reservation and code allocation across API instances.
        await dbContext.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(hashtext({0}))",
            [$"student-fee-ledger:admission-seat:{branchProgram.BranchProgramId}"],
            cancellationToken);
        await dbContext.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(hashtext({0}))",
            ["student-fee-ledger:admission-code"],
            cancellationToken);

        var reservedSeats = await admissionRepository.CountReservedSeatsAsync(
            branchProgram.BranchProgramId,
            cancellationToken);
        if (reservedSeats >= branchProgram.SeatCapacity)
        {
            throw new InvalidOperationException(
                $"No seats are available for {program.ProgramName} at {branch.BranchName}.");
        }

        if (!request.ConfirmRepeatedProgram &&
            await admissionRepository.StudentHasActiveProgramAsync(
                student.StudentId,
                program.ProgramId,
                cancellationToken))
        {
            throw new ConfirmationRequiredException(
                "This student already has an active admission in the selected program. " +
                "Confirm the repeated program enrollment to continue.");
        }

        if (!request.ConfirmRepeatedCourse)
        {
            foreach (var priced in pricedCourses)
            {
                if (await admissionRepository.StudentHasActiveCourseAsync(
                        student.StudentId,
                        priced.ProgramCourse.CourseId,
                        cancellationToken))
                {
                    throw new ConfirmationRequiredException(
                        $"This student is already enrolled in " +
                        $"{priced.ProgramCourse.Course.CourseName}. " +
                        "Confirm the repeated course enrollment to continue.");
                }
            }
        }

        var admission = new Admission
        {
            StudentId = student.StudentId,
            BranchProgramId = branchProgram.BranchProgramId,
            AdmissionCode = await admissionRepository.GetNextAdmissionCodeAsync(
                cancellationToken),
            TotalPayable = pricedCourses.Sum(x => x.PayableAmount),
            IsPosted = false,
            IsArchived = false,
            AdmissionDate = now
        };

        await admissionRepository.AddAsync(admission, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var priced in pricedCourses)
        {
            dbContext.AdmissionCourses.Add(new AdmissionCourse
            {
                AdmissionId = admission.AdmissionId,
                ProgramCourseId = priced.ProgramCourse.ProgramCourseId,
                CourseFeeHistoryId = priced.Fee.CourseFeeHistoryId,
                FeeSnapshot = priced.Fee.FeeAmount,
                DiscountPercent = priced.DiscountPercent,
                DiscountAmount = priced.DiscountAmount,
                PayableAmount = priced.PayableAmount
            });
        }

        await admissionRepository.AddCodeHistoryAsync(
            new AdmissionCodeHistory
            {
                AdmissionId = admission.AdmissionId,
                AdmissionCode = admission.AdmissionCode,
                Status = "Assigned",
                ChangedAt = now
            },
            cancellationToken);

        await auditLogService.RecordAsync(
            "Admission",
            admission.AdmissionId,
            "Created",
            $"AdmissionCode={admission.AdmissionCode};StudentCode={student.StudentCode};" +
            $"BranchCode={branch.BranchCode};ProgramCode={program.ProgramCode};" +
            $"Courses={string.Join(',', pricedCourses.Select(x => x.ProgramCourse.Course.CourseCode))};" +
            $"TotalPayable={admission.TotalPayable}",
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var saved = await admissionRepository.GetByIdAsync(
            admission.AdmissionId,
            cancellationToken);
        return Map(saved!);
    }

    public async Task<AdmissionResponse?> UpdateAsync(
        long admissionId,
        UpdateAdmissionRequest request,
        CancellationToken cancellationToken = default)
    {
        var selections = NormalizeSelections(request.Courses);

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var admission = await admissionRepository.GetByIdAsync(
            admissionId,
            cancellationToken);
        if (admission is null)
        {
            return null;
        }

        EnsureEditable(admission);

        var student = await studentRepository.GetByIdAsync(
            request.StudentId,
            cancellationToken)
            ?? throw new ArgumentException("Selected student was not found.", nameof(request));

        var branch = await branchRepository.GetByIdAsync(
            request.BranchId,
            cancellationToken)
            ?? throw new ArgumentException("Selected branch was not found.", nameof(request));
        if (!branch.IsActive)
        {
            throw new ArgumentException("Selected branch is inactive.", nameof(request));
        }

        var program = await programRepository.GetByIdAsync(
            request.ProgramId,
            cancellationToken)
            ?? throw new ArgumentException("Selected program was not found.", nameof(request));
        if (!program.IsActive)
        {
            throw new ArgumentException("Selected program is inactive.", nameof(request));
        }

        var branchProgram = await programRepository.GetBranchProgramAsync(
            program.ProgramId,
            branch.BranchId,
            cancellationToken)
            ?? throw new ArgumentException(
                $"Program {program.ProgramCode} is not offered at branch {branch.BranchCode}.",
                nameof(request));
        if (!branchProgram.IsActive)
        {
            throw new ArgumentException(
                $"Program {program.ProgramCode} is inactive at branch {branch.BranchCode}.",
                nameof(request));
        }

        if (branchProgram.BranchProgramId != admission.BranchProgramId)
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                "SELECT pg_advisory_xact_lock(hashtext({0}))",
                [$"student-fee-ledger:admission-seat:{branchProgram.BranchProgramId}"],
                cancellationToken);

            var reservedSeats = await admissionRepository.CountReservedSeatsAsync(
                branchProgram.BranchProgramId,
                cancellationToken);
            if (reservedSeats >= branchProgram.SeatCapacity)
            {
                throw new InvalidOperationException(
                    $"No seats are available for {program.ProgramName} at {branch.BranchName}.");
            }
        }

        var now = DateTimeOffset.UtcNow;
        var pricedCourses = await PriceCoursesAsync(
            program.ProgramId,
            selections,
            now,
            cancellationToken);

        admission.StudentId = student.StudentId;
        admission.BranchProgramId = branchProgram.BranchProgramId;
        admission.TotalPayable = pricedCourses.Sum(x => x.PayableAmount);

        admissionRepository.RemoveAdmissionCourses(admission.AdmissionCourses);
        admission.AdmissionCourses.Clear();

        foreach (var priced in pricedCourses)
        {
            admission.AdmissionCourses.Add(new AdmissionCourse
            {
                AdmissionId = admission.AdmissionId,
                ProgramCourseId = priced.ProgramCourse.ProgramCourseId,
                CourseFeeHistoryId = priced.Fee.CourseFeeHistoryId,
                FeeSnapshot = priced.Fee.FeeAmount,
                DiscountPercent = priced.DiscountPercent,
                DiscountAmount = priced.DiscountAmount,
                PayableAmount = priced.PayableAmount
            });
        }

        await auditLogService.RecordAsync(
            "Admission",
            admission.AdmissionId,
            "Updated",
            $"AdmissionCode={admission.AdmissionCode};StudentCode={student.StudentCode};" +
            $"TotalPayable={admission.TotalPayable}",
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var saved = await admissionRepository.GetByIdAsync(
            admission.AdmissionId,
            cancellationToken);
        return Map(saved!);
    }

    public async Task<AdmissionResponse?> PostAsync(
        long admissionId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var admission = await admissionRepository.GetByIdAsync(
            admissionId,
            cancellationToken);
        if (admission is null)
        {
            return null;
        }

        if (admission.IsArchived)
        {
            throw new InvalidOperationException(
                "Archived admissions cannot be posted.");
        }

        if (admission.AdmissionCourses.Count == 0)
        {
            throw new InvalidOperationException(
                "An admission must have at least one course before it can be posted.");
        }

        if (!admission.IsPosted)
        {
            admission.IsPosted = true;
            admission.PostedAt = DateTimeOffset.UtcNow;

            await auditLogService.RecordAsync(
                "Admission",
                admission.AdmissionId,
                "Posted",
                $"AdmissionCode={admission.AdmissionCode};TotalPayable={admission.TotalPayable}",
                cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Map(admission);
    }

    public async Task<AdmissionResponse?> ArchiveAsync(
        long admissionId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var admission = await admissionRepository.GetByIdAsync(
            admissionId,
            cancellationToken);
        if (admission is null)
        {
            return null;
        }

        if (admission.IsPosted)
        {
            throw new InvalidOperationException(
                "Posted admissions must be archived through the refund workflow.");
        }

        if (!admission.IsArchived)
        {
            if (admission.AdmissionId > int.MaxValue)
            {
                throw new InvalidOperationException(
                    "The admission code sentinel range is exhausted.");
            }

            var archivedCode = admission.AdmissionCode;
            var now = DateTimeOffset.UtcNow;

            var history = new AdmissionCodeHistory
            {
                AdmissionId = admission.AdmissionId,
                AdmissionCode = archivedCode,
                Status = "Archived",
                ChangedAt = now
            };
            admission.CodeHistory.Add(history);
            await admissionRepository.AddCodeHistoryAsync(history, cancellationToken);

            admission.IsArchived = true;
            admission.ArchivedAt = now;
            // Release the positive business code for reuse while keeping the
            // internal row identity and the original code in history.
            admission.AdmissionCode = -(int)admission.AdmissionId;

            await auditLogService.RecordAsync(
                "Admission",
                admission.AdmissionId,
                "Archived",
                $"AdmissionCode={archivedCode};StudentCode={admission.Student.StudentCode}",
                cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Map(admission);
    }

    private async Task<IReadOnlyList<PricedCourse>> PriceCoursesAsync(
        int programId,
        IReadOnlyList<AdmissionCourseRequest> selections,
        DateTimeOffset at,
        CancellationToken cancellationToken)
    {
        var priced = new List<PricedCourse>(selections.Count);

        foreach (var selection in selections)
        {
            var programCourse = await programRepository.GetProgramCourseAsync(
                programId,
                selection.CourseId,
                cancellationToken)
                ?? throw new ArgumentException(
                    $"Course {selection.CourseId} is not part of the selected program.",
                    nameof(selections));

            if (!programCourse.IsActive)
            {
                throw new ArgumentException(
                    $"Course {programCourse.Course.CourseCode} is no longer offered by this program.",
                    nameof(selections));
            }

            if (!programCourse.Course.IsActive)
            {
                throw new ArgumentException(
                    $"Course {programCourse.Course.CourseCode} is inactive.",
                    nameof(selections));
            }

            var fee = await courseFeeRepository.GetApplicableAsync(
                selection.CourseId,
                at,
                cancellationToken)
                ?? throw new InvalidOperationException(
                    $"Course {programCourse.Course.CourseCode} has no fee configured for the admission date.");

            var discountAmount = AdmissionPricing.CalculateDiscount(
                fee.FeeAmount,
                selection.DiscountPercent);
            var payableAmount = AdmissionPricing.CalculatePayable(
                fee.FeeAmount,
                discountAmount);

            priced.Add(new PricedCourse(
                programCourse,
                fee,
                selection.DiscountPercent,
                discountAmount,
                payableAmount));
        }

        return priced;
    }

    private static IReadOnlyList<AdmissionCourseRequest> NormalizeSelections(
        List<AdmissionCourseRequest>? courses)
    {
        if (courses is null || courses.Count == 0)
        {
            throw new ArgumentException("Select at least one course.");
        }

        if (courses.GroupBy(x => x.CourseId).Any(group => group.Count() > 1))
        {
            throw new ArgumentException("The same course cannot be selected twice.");
        }

        foreach (var course in courses)
        {
            if (course.DiscountPercent < 0 || course.DiscountPercent > 100)
            {
                throw new ArgumentException(
                    "Discount percentage must be between 0 and 100.");
            }

            if (decimal.Round(course.DiscountPercent, 2) != course.DiscountPercent)
            {
                throw new ArgumentException(
                    "Discount percentage can have at most two decimal places.");
            }
        }

        return courses;
    }

    private static void EnsureEditable(Admission admission)
    {
        if (admission.IsArchived)
        {
            throw new InvalidOperationException(
                "Archived admissions cannot be edited.");
        }

        if (admission.IsPosted)
        {
            throw new InvalidOperationException(
                "Posted admissions cannot be edited.");
        }
    }

    private static long CalculatePaid(Admission admission) =>
        AdmissionBalance.CalculatePaid(admission.Payments, admission.Refunds);

    private static AdmissionResponse Map(Admission admission)
    {
        var courses = admission.AdmissionCourses
            .OrderBy(x => x.ProgramCourse.Course.CourseCode)
            .Select(x => new AdmissionCourseResponse(
                x.AdmissionCourseId,
                x.ProgramCourse.CourseId,
                x.ProgramCourse.Course.CourseCode,
                x.ProgramCourse.Course.CourseName,
                x.CourseFeeHistoryId,
                x.FeeSnapshot,
                x.DiscountPercent,
                x.DiscountAmount,
                x.PayableAmount))
            .ToList();

        var totalFee = courses.Sum(x => x.FeeSnapshot);
        var totalDiscount = courses.Sum(x => x.DiscountAmount);
        var totalPaid = CalculatePaid(admission);

        // Archived rows keep their original code in history because the live
        // positive code is released for reuse.
        var admissionCode = AdmissionCodeResolver.Resolve(admission);

        return new AdmissionResponse(
            admission.AdmissionId,
            admissionCode,
            admission.StudentId,
            admission.Student.StudentCode,
            admission.Student.StudentName,
            admission.Student.Mobile,
            admission.BranchProgram.BranchId,
            admission.BranchProgram.Branch.BranchCode,
            admission.BranchProgram.Branch.BranchName,
            admission.BranchProgram.ProgramId,
            admission.BranchProgram.Program.ProgramCode,
            admission.BranchProgram.Program.ProgramName,
            admission.IsPosted,
            admission.IsArchived,
            admission.AdmissionDate,
            admission.PostedAt,
            admission.ArchivedAt,
            totalFee,
            totalDiscount,
            admission.TotalPayable,
            totalPaid,
            AdmissionBalance.CalculateDue(admission.TotalPayable, totalPaid),
            courses);
    }

    private sealed record PricedCourse(
        ProgramCourse ProgramCourse,
        CourseFeeHistory Fee,
        decimal DiscountPercent,
        long DiscountAmount,
        long PayableAmount);
}
