namespace StudentFeeLedger.Api.Models.Entities;

public sealed class Branch
{
    public int BranchId { get; set; }
    public string BranchCode { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public ICollection<BranchProgram> BranchPrograms { get; set; } = [];
    public ICollection<Payment> Payments { get; set; } = [];
    public ICollection<Refund> Refunds { get; set; } = [];
}

public sealed class Program
{
    public int ProgramId { get; set; }
    public string ProgramCode { get; set; } = string.Empty;
    public string ProgramName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public ICollection<BranchProgram> BranchPrograms { get; set; } = [];
    public ICollection<ProgramCourse> ProgramCourses { get; set; } = [];
}

public sealed class BranchProgram
{
    public long BranchProgramId { get; set; }
    public int BranchId { get; set; }
    public int ProgramId { get; set; }
    public int SeatCapacity { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public Branch Branch { get; set; } = null!;
    public Program Program { get; set; } = null!;
    public ICollection<Admission> Admissions { get; set; } = [];
}

public sealed class Course
{
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public ICollection<ProgramCourse> ProgramCourses { get; set; } = [];
    public ICollection<CourseFeeHistory> FeeHistory { get; set; } = [];
}

public sealed class ProgramCourse
{
    public int ProgramCourseId { get; set; }
    public int ProgramId { get; set; }
    public int CourseId { get; set; }
    public bool IsActive { get; set; } = true;
    public Program Program { get; set; } = null!;
    public Course Course { get; set; } = null!;
    public ICollection<AdmissionCourse> AdmissionCourses { get; set; } = [];
}

public sealed class CourseFeeHistory
{
    public long CourseFeeHistoryId { get; set; }
    public int CourseId { get; set; }
    public long FeeAmount { get; set; }
    public DateTimeOffset EffectiveFrom { get; set; }
    public DateTimeOffset? EffectiveTo { get; set; }
    public Course Course { get; set; } = null!;
    public ICollection<AdmissionCourse> AdmissionCourses { get; set; } = [];
}

public sealed class Student
{
    public long StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string? Address { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public ICollection<Admission> Admissions { get; set; } = [];
}

public sealed class Admission
{
    public long AdmissionId { get; set; }
    public long StudentId { get; set; }
    public long BranchProgramId { get; set; }
    public int AdmissionCode { get; set; }
    public long TotalPayable { get; set; }
    public bool IsPosted { get; set; }
    public bool IsArchived { get; set; }
    public DateTimeOffset AdmissionDate { get; set; }
    public DateTimeOffset? PostedAt { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }
    public Student Student { get; set; } = null!;
    public BranchProgram BranchProgram { get; set; } = null!;
    public ICollection<AdmissionCourse> AdmissionCourses { get; set; } = [];
    public ICollection<Payment> Payments { get; set; } = [];
    public ICollection<Refund> Refunds { get; set; } = [];
    public ICollection<AdmissionCodeHistory> CodeHistory { get; set; } = [];
}

public sealed class AdmissionCourse
{
    public long AdmissionCourseId { get; set; }
    public long AdmissionId { get; set; }
    public int ProgramCourseId { get; set; }
    public long CourseFeeHistoryId { get; set; }
    public long FeeSnapshot { get; set; }
    public decimal DiscountPercent { get; set; }
    public long DiscountAmount { get; set; }
    public long PayableAmount { get; set; }
    public Admission Admission { get; set; } = null!;
    public ProgramCourse ProgramCourse { get; set; } = null!;
    public CourseFeeHistory CourseFeeHistory { get; set; } = null!;
}

public sealed class Payment
{
    public long PaymentId { get; set; }
    public string PaymentCode { get; set; } = string.Empty;
    public long AdmissionId { get; set; }
    public int BranchId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public long Amount { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public DateTimeOffset? PostedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? IdempotencyKey { get; set; }
    public Admission Admission { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public PaymentReversal? Reversal { get; set; }
    public ICollection<RefundAllocation> RefundAllocations { get; set; } = [];
}

public sealed class PaymentReversal
{
    public long ReversalId { get; set; }
    public string ReversalCode { get; set; } = string.Empty;
    public long PaymentId { get; set; }
    public long Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset ReversedAt { get; set; }
    public Payment Payment { get; set; } = null!;
}

public sealed class Refund
{
    public long RefundId { get; set; }
    public string RefundCode { get; set; } = string.Empty;
    public long AdmissionId { get; set; }
    public int BranchId { get; set; }
    public long Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset RefundedAt { get; set; }
    public Admission Admission { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public ICollection<RefundAllocation> Allocations { get; set; } = [];
}

public sealed class RefundAllocation
{
    public long RefundAllocationId { get; set; }
    public long RefundId { get; set; }
    public long PaymentId { get; set; }
    public long AllocatedAmount { get; set; }
    public Refund Refund { get; set; } = null!;
    public Payment Payment { get; set; } = null!;
}

public sealed class ReceiptCounter
{
    public long ReceiptCounterId { get; set; }
    public int BranchId { get; set; }
    public DateOnly PaymentDate { get; set; }
    public int LastSerial { get; set; }
    public Branch Branch { get; set; } = null!;
}

public sealed class AdmissionCodeHistory
{
    public long CodeHistoryId { get; set; }
    public long AdmissionId { get; set; }
    public int AdmissionCode { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset ChangedAt { get; set; }
    public Admission Admission { get; set; } = null!;
}

public sealed class AuditLog
{
    public long AuditLogId { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public long EntityId { get; set; }
    public string Action { get; set; } = string.Empty;
    public DateTimeOffset ActionAt { get; set; }
    public string? Details { get; set; }
}
