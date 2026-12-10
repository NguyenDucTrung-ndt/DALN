using TruckLink.Models.Entities;

namespace TruckLink.Services.Interfaces;

public interface IDispatchService
{
    Task<DispatchCandidatesResult> GetEligibleCandidatesAsync(int shipmentId, CancellationToken cancellationToken = default);

    Task<DispatchResult> AssignShipmentAsync(
        int shipmentId,
        int vehicleId,
        int driverId,
        decimal? finalPrice,
        string dispatcherUserId,
        string? dispatchNote,
        byte[]? expectedRowVersion = null,
        CancellationToken cancellationToken = default);

    Task<DispatchResult> DriverConfirmAssignmentAsync(
        int shipmentId,
        string driverUserId,
        CancellationToken cancellationToken = default);
}

public record DispatchVehicleCandidate(
    Vehicle Vehicle,
    bool IsEligible,
    bool SameDepot,
    IReadOnlyList<string> Reasons);

public record DispatchDriverCandidate(
    Driver Driver,
    bool IsEligible,
    bool SameDepot,
    IReadOnlyList<string> Reasons);

public record DispatchCandidatesResult(
    bool Found,
    Shipment? Shipment,
    IReadOnlyList<DispatchVehicleCandidate> Vehicles,
    IReadOnlyList<DispatchDriverCandidate> Drivers);

public record DispatchResult(bool Succeeded, string Message, int? BookingId = null);
