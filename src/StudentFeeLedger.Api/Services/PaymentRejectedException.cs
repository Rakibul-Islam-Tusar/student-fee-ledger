namespace StudentFeeLedger.Api.Services;

/// <summary>
/// A payment passed request validation but violates a financial rule, such as
/// paying more than the outstanding due. Mapped to HTTP 422.
/// </summary>
public sealed class PaymentRejectedException(string message) : Exception(message);
