using Microsoft.AspNetCore.SignalR;
using TruckLink.Data;
using TruckLink.Hubs;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Services.Implementations;

public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IHubContext<TruckLinkHub> _hubContext;

    public NotificationService(ApplicationDbContext dbContext, IHubContext<TruckLinkHub> hubContext)
    {
        _dbContext = dbContext;
        _hubContext = hubContext;
    }

    public async Task CreateAndSendAsync(
        string userId,
        string title,
        string message,
        NotificationType type,
        string? relatedEntityType = null,
        int? relatedEntityId = null,
        string? actionUrl = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return;
        }

        var now = DateTime.UtcNow;
        _dbContext.Notifications.Add(new Notification
        {
            UserId = userId,
            Title = title,
            Message = message,
            Type = type,
            RelatedEntityType = relatedEntityType,
            RelatedEntityId = relatedEntityId,
            ActionUrl = actionUrl,
            IsRead = false,
            CreatedAt = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _hubContext.Clients.User(userId).SendAsync("ReceiveNotification", new
        {
            title,
            message,
            actionUrl,
            createdAt = now
        }, cancellationToken);
    }

    public async Task CreateBatchAsync(
        IEnumerable<string> userIds,
        string title,
        string message,
        NotificationType type,
        string? relatedEntityType = null,
        int? relatedEntityId = null,
        string? actionUrl = null,
        CancellationToken cancellationToken = default)
    {
        var distinctIds = userIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();

        if (distinctIds.Count == 0)
        {
            return;
        }

        var now = DateTime.UtcNow;
        foreach (var uid in distinctIds)
        {
            _dbContext.Notifications.Add(new Notification
            {
                UserId = uid,
                Title = title,
                Message = message,
                Type = type,
                RelatedEntityType = relatedEntityType,
                RelatedEntityId = relatedEntityId,
                ActionUrl = actionUrl,
                IsRead = false,
                CreatedAt = now
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var payload = new
        {
            title,
            message,
            actionUrl,
            createdAt = now
        };

        await _hubContext.Clients.Users(distinctIds).SendAsync("ReceiveNotification", payload, cancellationToken);
    }
}
