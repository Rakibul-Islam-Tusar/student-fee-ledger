using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Database;
using StudentFeeLedger.Api.Models.DTOs;
using StudentFeeLedger.Api.Models.Entities;
using StudentFeeLedger.Api.Repositories;

namespace StudentFeeLedger.Api.Services;

public sealed class StudentService(
    AppDbContext dbContext,
    IStudentRepository studentRepository,
    IAuditLogService auditLogService) : IStudentService
{
    public async Task<StudentResponse> CreateAsync(
        CreateStudentRequest request,
        CancellationToken cancellationToken = default)
    {
        var studentName = request.StudentName.Trim();
        if (string.IsNullOrWhiteSpace(studentName))
        {
            throw new ArgumentException("Student name is required.", nameof(request));
        }

        var mobile = request.Mobile.Trim();
        if (string.IsNullOrWhiteSpace(mobile))
        {
            throw new ArgumentException("Mobile number is required.", nameof(request));
        }

        var address = NormalizeAddress(request.Address);

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var studentDate = BusinessTime.ToBusinessDate(DateTimeOffset.UtcNow);
        var codePrefix = StudentCodeFormatter.BuildPrefix(studentDate);

        // Serialize code allocation per day and mobile registration across
        // API instances.
        await dbContext.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(hashtext({0}))",
            [$"student-fee-ledger:student-code:{codePrefix}"],
            cancellationToken);
        await dbContext.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(hashtext({0}))",
            [$"student-fee-ledger:student-mobile:{mobile}"],
            cancellationToken);

        if (await studentRepository.MobileExistsAsync(mobile, null, cancellationToken))
        {
            throw new InvalidOperationException(
                "A student with this mobile number already exists.");
        }

        var highestSerial = await studentRepository.GetHighestSerialAsync(
            codePrefix,
            cancellationToken);

        var nextSerial = highestSerial is null
            ? StudentCodeFormatter.FirstSerial
            : highestSerial.Value + 1;
        if (nextSerial > StudentCodeFormatter.LastSerial)
        {
            throw new InvalidOperationException(
                "No available student code serial remains for this date.");
        }

        var student = new Student
        {
            StudentCode = StudentCodeFormatter.Build(studentDate, nextSerial),
            StudentName = studentName,
            Mobile = mobile,
            Address = address,
            CreatedAt = DateTimeOffset.UtcNow
        };

        await studentRepository.AddAsync(student, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.RecordAsync(
            "Student",
            student.StudentId,
            "Created",
            $"StudentCode={student.StudentCode};Mobile={student.Mobile}",
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Map(student);
    }

    public async Task<PagedResponse<StudentResponse>> GetPageAsync(
        int page,
        int pageSize,
        int? branchId = null,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var skip = (page - 1) * pageSize;
        var students = await studentRepository.GetPageAsync(
            skip,
            pageSize,
            branchId,
            cancellationToken);
        var totalCount = await studentRepository.CountAsync(branchId, cancellationToken);

        return new PagedResponse<StudentResponse>(
            students.Select(student => Map(student, branchId)).ToList(),
            page,
            pageSize,
            totalCount);
    }

    public async Task<StudentResponse?> GetByIdAsync(
        long studentId,
        CancellationToken cancellationToken = default)
    {
        var student = await studentRepository.GetByIdAsync(studentId, cancellationToken);
        return student is null ? null : Map(student);
    }

    public async Task<StudentResponse?> UpdateAsync(
        long studentId,
        UpdateStudentRequest request,
        CancellationToken cancellationToken = default)
    {
        var studentName = request.StudentName.Trim();
        if (string.IsNullOrWhiteSpace(studentName))
        {
            throw new ArgumentException("Student name is required.", nameof(request));
        }

        var mobile = request.Mobile.Trim();
        if (string.IsNullOrWhiteSpace(mobile))
        {
            throw new ArgumentException("Mobile number is required.", nameof(request));
        }

        var address = NormalizeAddress(request.Address);

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        await dbContext.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(hashtext({0}))",
            [$"student-fee-ledger:student-mobile:{mobile}"],
            cancellationToken);

        var student = await studentRepository.GetByIdAsync(studentId, cancellationToken);
        if (student is null)
        {
            return null;
        }

        if (await studentRepository.MobileExistsAsync(
                mobile,
                student.StudentId,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "A student with this mobile number already exists.");
        }

        var oldMobile = student.Mobile;
        student.StudentName = studentName;
        student.Mobile = mobile;
        student.Address = address;
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.RecordAsync(
            "Student",
            student.StudentId,
            "Updated",
            $"StudentCode={student.StudentCode};OldMobile={oldMobile};" +
            $"NewMobile={student.Mobile}",
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Map(student);
    }

    private static string? NormalizeAddress(string? address)
    {
        var trimmed = address?.Trim();
        return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
    }

    private static StudentResponse Map(Student student, int? branchId = null)
    {
        var admissions = student.Admissions
            .Where(x => !x.IsArchived &&
                (!branchId.HasValue ||
                 x.BranchProgram.BranchId == branchId.Value))
            .ToList();
        var paid = admissions.Sum(x => AdmissionBalance.CalculatePaid(
            x.Payments,
            x.Refunds));
        var payable = admissions.Sum(x => x.TotalPayable);

        return new StudentResponse(
            student.StudentId,
            student.StudentCode,
            student.StudentName,
            student.Mobile,
            student.Address,
            student.CreatedAt,
            admissions.Count,
            admissions
                .Select(x => x.BranchProgram.Program.ProgramName)
                .Distinct()
                .OrderBy(x => x)
                .ToList(),
            payable,
            paid,
            AdmissionBalance.CalculateDue(payable, paid));
    }
}
