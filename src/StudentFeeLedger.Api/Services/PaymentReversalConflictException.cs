namespace StudentFeeLedger.Api.Services;

public sealed class PaymentReversalConflictException(string message) : Exception(message);
