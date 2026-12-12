namespace StudentFeeLedger.Api.Services;

/// <summary>
/// Raised when a repeated program or course enrollment needs an explicit
/// operator confirmation before the admission can be saved.
/// </summary>
public sealed class ConfirmationRequiredException(string message) : Exception(message);
