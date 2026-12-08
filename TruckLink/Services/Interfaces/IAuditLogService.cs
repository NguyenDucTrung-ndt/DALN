namespace TruckLink.Services.Interfaces;

public interface IAuditLogService
{
    Task LogAsync(
        string adminUserId,
        string action,
        string targetEntity,
        string targetEntityId,
        string? oldValueJson,
        string? newValueJson,
        string? reason,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}
