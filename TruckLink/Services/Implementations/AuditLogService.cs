using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Services.Interfaces;

namespace TruckLink.Services.Implementations;

public class AuditLogService : IAuditLogService
{
    private readonly ApplicationDbContext _dbContext;

    public AuditLogService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task LogAsync(
        string adminUserId,
        string action,
        string targetEntity,
        string targetEntityId,
        string? oldValueJson,
        string? newValueJson,
        string? reason,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        _dbContext.AdminAuditLogs.Add(new AdminAuditLog
        {
            AdminUserId = adminUserId,
            Action = action,
            TargetEntity = targetEntity,
            TargetEntityId = targetEntityId,
            OldValueJson = oldValueJson,
            NewValueJson = newValueJson,
            Reason = reason,
            IpAddress = ipAddress,
            CreatedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
