using System.ComponentModel.DataAnnotations;

namespace StudentFeeLedger.Api.Models.DTOs;

public sealed class CreatePaymentRequest
{
    [Range(1, long.MaxValue)]
    public long Amount { get; set; }

    [Range(1, int.MaxValue)]
    public int BranchId { get; set; }

    public DateTimeOffset? ReceivedAt { get; set; }

    [StringLength(100)]
    public string? IdempotencyKey { get; set; }
}

public sealed class CreatePaymentReversalRequest
{
    [Required]
    [StringLength(1000, MinimumLength = 1)]
    public string Reason { get; set; } = string.Empty;
}

public sealed record PaymentResponse(
    long PaymentId,
    string PaymentCode,
    long AdmissionId,
    int AdmissionCode,
    string StudentCode,
    string StudentName,
    string Mobile,
    int BranchId,
    string BranchCode,
    string BranchName,
    long Amount,
    string ReceiptNumber,
    DateTimeOffset ReceivedAt,
    DateTimeOffset? PostedAt,
    string Status,
    bool IsReversed,
    string? ReversalReason,
    DateTimeOffset? ReversedAt,
    long AdmissionPayable,
    long AdmissionPaid,
    long AdmissionDue);
