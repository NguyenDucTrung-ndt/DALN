using TruckLink.Models.Entities;

namespace TruckLink.Services.Interfaces;

public interface IVehicleMatchingService
{
    VehicleMatchResult CheckCompatibility(Vehicle vehicle, ShipmentRequirement requirement);
    DriverLicenseCheckResult CheckDriverLicenseCompatibility(string? licenseClass, Vehicle vehicle);
    IQueryable<Shipment> FilterCompatibleShipments(IQueryable<Shipment> query, int driverId, int? specificVehicleId = null);
    Task<IReadOnlyList<string>> FindMatchingDriverUserIdsAsync(ShipmentRequirement requirement, CancellationToken cancellationToken = default);
}

public record VehicleMatchResult(bool IsCompatible, IReadOnlyList<string> MismatchReasons);
public record DriverLicenseCheckResult(bool IsCompatible, string? Reason);
