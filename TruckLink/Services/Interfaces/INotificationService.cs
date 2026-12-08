using TruckLink.Models.Enums;

namespace TruckLink.Services.Interfaces;

public interface INotificationService
{
    Task CreateAndSendAsync(
        string userId,
        string title,
        string message,
        NotificationType type,
        string? relatedEntityType = null,
        int? relatedEntityId = null,
        string? actionUrl = null,
        CancellationToken cancellationToken = default);

    Task CreateBatchAsync(
        IEnumerable<string> userIds,
        string title,
        string message,
        NotificationType type,
        string? relatedEntityType = null,
        int? relatedEntityId = null,
        string? actionUrl = null,
        CancellationToken cancellationToken = default);
}
