using TruckLink.Models.Enums;

namespace TruckLink.Services.Interfaces;

public interface IShipmentLifecycleService
{
    Task<LifecycleResult> DriverAdvanceStatusAsync(
        int shipmentId,
        string driverUserId,
        ShipmentStatus targetStatus,
        string? note,
        IFormFile? proofImage = null,
        CancellationToken cancellationToken = default);

    Task<LifecycleResult> ShipperConfirmCompletedAsync(
        int shipmentId,
        string shipperUserId,
        string? note = null,
        CancellationToken cancellationToken = default);

    Task<LifecycleResult> ReportDisputeAsync(
        int shipmentId,
        string reporterUserId,
        ComplaintCategory category,
        string title,
        string description,
        IFormFile? evidenceImage = null,
        CancellationToken cancellationToken = default);
}

public record LifecycleResult(bool Succeeded, string Message);
