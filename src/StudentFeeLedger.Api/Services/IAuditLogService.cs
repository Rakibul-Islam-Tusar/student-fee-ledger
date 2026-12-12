namespace StudentFeeLedger.Api.Services;

public interface IAuditLogService
{
    Task RecordAsync(
        string entityName,
        long entityId,
        string action,
        string? details = null,
        CancellationToken cancellationToken = default);
}
