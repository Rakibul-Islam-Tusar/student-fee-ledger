using StudentFeeLedger.Api.Models.Entities;

namespace StudentFeeLedger.Api.Repositories;

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default);
}
