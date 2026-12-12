using StudentFeeLedger.Api.Models.Entities;
using StudentFeeLedger.Api.Repositories;

namespace StudentFeeLedger.Api.Services;

public sealed class AuditLogService(IAuditLogRepository auditLogRepository)
    : IAuditLogService
{
    public Task RecordAsync(
        string entityName,
        long entityId,
        string action,
        string? details = null,
        CancellationToken cancellationToken = default)
    {
        var auditLog = new AuditLog
        {
            EntityName = entityName,
            EntityId = entityId,
            Action = action,
            ActionAt = DateTimeOffset.UtcNow,
            Details = details
        };

        // The scoped DbContext owns the unit of work. The caller can include
        // this write in the same transaction as the business operation.
        return auditLogRepository.AddAsync(auditLog, cancellationToken);
    }
}
