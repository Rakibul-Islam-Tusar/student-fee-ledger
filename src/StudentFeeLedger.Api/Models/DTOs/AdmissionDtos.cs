using System.ComponentModel.DataAnnotations;

namespace StudentFeeLedger.Api.Models.DTOs;

public sealed class AdmissionCourseRequest
{
    [Range(1, int.MaxValue)]
    public int CourseId { get; set; }

    [Range(typeof(decimal), "0", "100")]
    public decimal DiscountPercent { get; set; }
}

public sealed class CreateAdmissionRequest
{
    [Range(1, long.MaxValue)]
    public long StudentId { get; set; }

    [Range(1, int.MaxValue)]
    public int BranchId { get; set; }

    [Range(1, int.MaxValue)]
    public int ProgramId { get; set; }

    [Required]
    public List<AdmissionCourseRequest> Courses { get; set; } = [];

    public bool ConfirmRepeatedProgram { get; set; }

    public bool ConfirmRepeatedCourse { get; set; }
}

public sealed class UpdateAdmissionRequest
{
    [Range(1, long.MaxValue)]
    public long StudentId { get; set; }

    [Range(1, int.MaxValue)]
    public int BranchId { get; set; }

    [Range(1, int.MaxValue)]
    public int ProgramId { get; set; }

    [Required]
    public List<AdmissionCourseRequest> Courses { get; set; } = [];
}

public sealed record AdmissionCourseResponse(
    long AdmissionCourseId,
    int CourseId,
    string CourseCode,
    string CourseName,
    long CourseFeeHistoryId,
    long FeeSnapshot,
    decimal DiscountPercent,
    long DiscountAmount,
    long PayableAmount);

public sealed record AdmissionResponse(
    long AdmissionId,
    int AdmissionCode,
    long StudentId,
    string StudentCode,
    string StudentName,
    string Mobile,
    int BranchId,
    string BranchCode,
    string BranchName,
    int ProgramId,
    string ProgramCode,
    string ProgramName,
    bool IsPosted,
    bool IsArchived,
    DateTimeOffset AdmissionDate,
    DateTimeOffset? PostedAt,
    DateTimeOffset? ArchivedAt,
    long TotalFee,
    long TotalDiscount,
    long TotalPayable,
    long TotalPaid,
    long Due,
    IReadOnlyList<AdmissionCourseResponse> Courses);
