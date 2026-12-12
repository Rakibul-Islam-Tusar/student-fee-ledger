namespace StudentFeeLedger.Api.Models.DTOs;

public sealed record CollectionPaymentResponse(
    long PaymentId,
    string PaymentCode,
    string ReceiptNumber,
    long AdmissionId,
    int AdmissionCode,
    string StudentCode,
    string StudentName,
    long Amount,
    DateTimeOffset ReceivedAt);

public sealed record CollectionReversalResponse(
    long ReversalId,
    string ReversalCode,
    long PaymentId,
    string PaymentCode,
    string ReceiptNumber,
    long Amount,
    string Reason,
    DateTimeOffset ReversedAt);

public sealed record BranchCollectionResponse(
    int BranchId,
    string BranchCode,
    string BranchName,
    DateOnly Date,
    long GrossCollection,
    long TotalReversals,
    long NetCollection,
    IReadOnlyList<CollectionPaymentResponse> Payments,
    IReadOnlyList<CollectionReversalResponse> Reversals);
