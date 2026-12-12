using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Models.Entities;
using ProgramEntity = StudentFeeLedger.Api.Models.Entities.Program;

namespace StudentFeeLedger.Api.Database;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options)
{
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<ProgramEntity> Programs => Set<ProgramEntity>();
    public DbSet<BranchProgram> BranchPrograms => Set<BranchProgram>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<ProgramCourse> ProgramCourses => Set<ProgramCourse>();
    public DbSet<CourseFeeHistory> CourseFeeHistory => Set<CourseFeeHistory>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Admission> Admissions => Set<Admission>();
    public DbSet<AdmissionCourse> AdmissionCourses => Set<AdmissionCourse>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentReversal> PaymentReversals => Set<PaymentReversal>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<RefundAllocation> RefundAllocations => Set<RefundAllocation>();
    public DbSet<ReceiptCounter> ReceiptCounters => Set<ReceiptCounter>();
    public DbSet<AdmissionCodeHistory> AdmissionCodeHistory => Set<AdmissionCodeHistory>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Branch>(entity =>
        {
            entity.HasKey(x => x.BranchId);
            entity.HasIndex(x => x.BranchCode).IsUnique();
            entity.Property(x => x.BranchCode).HasMaxLength(3).IsRequired();
            entity.Property(x => x.BranchName).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<ProgramEntity>(entity =>
        {
            entity.HasKey(x => x.ProgramId);
            entity.HasIndex(x => x.ProgramCode).IsUnique();
            entity.Property(x => x.ProgramCode).HasMaxLength(30).IsRequired();
            entity.Property(x => x.ProgramName).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<BranchProgram>(entity =>
        {
            entity.HasKey(x => x.BranchProgramId);
            entity.HasIndex(x => new { x.BranchId, x.ProgramId }).IsUnique();
            entity.HasOne(x => x.Branch).WithMany(x => x.BranchPrograms).HasForeignKey(x => x.BranchId);
            entity.HasOne(x => x.Program).WithMany(x => x.BranchPrograms).HasForeignKey(x => x.ProgramId);
            entity.ToTable(t => t.HasCheckConstraint("CK_BranchProgram_SeatCapacity", "\"SeatCapacity\" >= 0"));
        });

        modelBuilder.Entity<Course>(entity =>
        {
            entity.HasKey(x => x.CourseId);
            entity.HasIndex(x => x.CourseCode).IsUnique();
            entity.Property(x => x.CourseCode).HasMaxLength(30).IsRequired();
            entity.Property(x => x.CourseName).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<ProgramCourse>(entity =>
        {
            entity.HasKey(x => x.ProgramCourseId);
            entity.HasIndex(x => new { x.ProgramId, x.CourseId }).IsUnique();
            entity.HasOne(x => x.Program).WithMany(x => x.ProgramCourses).HasForeignKey(x => x.ProgramId);
            entity.HasOne(x => x.Course).WithMany(x => x.ProgramCourses).HasForeignKey(x => x.CourseId);
        });

        modelBuilder.Entity<CourseFeeHistory>(entity =>
        {
            entity.HasKey(x => x.CourseFeeHistoryId);
            entity.HasOne(x => x.Course).WithMany(x => x.FeeHistory).HasForeignKey(x => x.CourseId);
            entity.ToTable(t => t.HasCheckConstraint("CK_CourseFeeHistory_FeeAmount", "\"FeeAmount\" >= 0"));
        });

        modelBuilder.Entity<Student>(entity =>
        {
            entity.HasKey(x => x.StudentId);
            entity.HasIndex(x => x.StudentCode).IsUnique();
            entity.HasIndex(x => x.Mobile).IsUnique();
            entity.Property(x => x.StudentCode).HasMaxLength(30).IsRequired();
            entity.Property(x => x.StudentName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Mobile).HasMaxLength(30).IsRequired();
        });

        modelBuilder.Entity<Admission>(entity =>
        {
            entity.HasKey(x => x.AdmissionId);
            entity.HasIndex(x => x.AdmissionCode).IsUnique();
            entity.HasOne(x => x.Student).WithMany(x => x.Admissions).HasForeignKey(x => x.StudentId);
            entity.HasOne(x => x.BranchProgram).WithMany(x => x.Admissions).HasForeignKey(x => x.BranchProgramId);
            entity.ToTable(t => t.HasCheckConstraint("CK_Admission_TotalPayable", "\"TotalPayable\" >= 0"));
        });

        modelBuilder.Entity<AdmissionCourse>(entity =>
        {
            entity.HasKey(x => x.AdmissionCourseId);
            entity.HasOne(x => x.Admission).WithMany(x => x.AdmissionCourses).HasForeignKey(x => x.AdmissionId);
            entity.HasOne(x => x.ProgramCourse).WithMany(x => x.AdmissionCourses).HasForeignKey(x => x.ProgramCourseId);
            entity.HasOne(x => x.CourseFeeHistory).WithMany(x => x.AdmissionCourses).HasForeignKey(x => x.CourseFeeHistoryId);
            entity.Property(x => x.DiscountPercent).HasPrecision(5, 2);
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_AdmissionCourse_DiscountPercent", "\"DiscountPercent\" >= 0 AND \"DiscountPercent\" <= 100");
                t.HasCheckConstraint("CK_AdmissionCourse_Amounts", "\"FeeSnapshot\" >= 0 AND \"DiscountAmount\" >= 0 AND \"PayableAmount\" >= 0");
            });
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(x => x.PaymentId);
            entity.HasIndex(x => x.PaymentCode).IsUnique();
            entity.HasIndex(x => x.ReceiptNumber).IsUnique();
            entity.HasIndex(x => x.IdempotencyKey).IsUnique().HasFilter("\"IdempotencyKey\" IS NOT NULL");
            entity.Property(x => x.PaymentCode).HasMaxLength(30).IsRequired();
            // Keep room for legacy receipts while all newly generated receipts
            // use the exact ten-digit formatter.
            entity.Property(x => x.ReceiptNumber).HasMaxLength(14).IsRequired();
            entity.HasOne(x => x.Admission).WithMany(x => x.Payments).HasForeignKey(x => x.AdmissionId);
            entity.HasOne(x => x.Branch).WithMany(x => x.Payments).HasForeignKey(x => x.BranchId);
            entity.ToTable(t => t.HasCheckConstraint("CK_Payment_Amount", "\"Amount\" > 0"));
        });

        modelBuilder.Entity<PaymentReversal>(entity =>
        {
            entity.HasKey(x => x.ReversalId);
            entity.HasIndex(x => x.ReversalCode).IsUnique();
            entity.HasIndex(x => x.PaymentId).IsUnique();
            entity.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
            entity.HasOne(x => x.Payment).WithOne(x => x.Reversal).HasForeignKey<PaymentReversal>(x => x.PaymentId);
            entity.ToTable(t => t.HasCheckConstraint("CK_PaymentReversal_Amount", "\"Amount\" > 0"));
        });

        modelBuilder.Entity<Refund>(entity =>
        {
            entity.HasKey(x => x.RefundId);
            entity.HasIndex(x => x.RefundCode).IsUnique();
            entity.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
            entity.HasOne(x => x.Admission).WithMany(x => x.Refunds).HasForeignKey(x => x.AdmissionId);
            entity.HasOne(x => x.Branch).WithMany(x => x.Refunds).HasForeignKey(x => x.BranchId);
            entity.ToTable(t => t.HasCheckConstraint("CK_Refund_Amount", "\"Amount\" > 0"));
        });

        modelBuilder.Entity<RefundAllocation>(entity =>
        {
            entity.HasKey(x => x.RefundAllocationId);
            entity.HasIndex(x => new { x.RefundId, x.PaymentId }).IsUnique();
            entity.HasOne(x => x.Refund).WithMany(x => x.Allocations).HasForeignKey(x => x.RefundId);
            entity.HasOne(x => x.Payment).WithMany(x => x.RefundAllocations).HasForeignKey(x => x.PaymentId);
            entity.ToTable(t => t.HasCheckConstraint("CK_RefundAllocation_Amount", "\"AllocatedAmount\" > 0"));
        });

        modelBuilder.Entity<ReceiptCounter>(entity =>
        {
            entity.HasKey(x => x.ReceiptCounterId);
            entity.HasIndex(x => new { x.BranchId, x.PaymentDate }).IsUnique();
            entity.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId);
             entity.ToTable(t => t.HasCheckConstraint("CK_ReceiptCounter_LastSerial", "\"LastSerial\" >= 0 AND \"LastSerial\" <= 9999999"));
        });

        modelBuilder.Entity<AdmissionCodeHistory>(entity =>
        {
            entity.HasKey(x => x.CodeHistoryId);
            entity.HasOne(x => x.Admission).WithMany(x => x.CodeHistory).HasForeignKey(x => x.AdmissionId);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(x => x.AuditLogId);
            entity.HasIndex(x => new { x.EntityName, x.EntityId });
            entity.Property(x => x.EntityName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Action).HasMaxLength(100).IsRequired();
        });
    }
}
