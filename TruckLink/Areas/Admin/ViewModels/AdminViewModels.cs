using TruckLink.Models.Entities;

namespace TruckLink.Areas.Admin.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalDrivers { get; set; }
    public int TotalShippers { get; set; }
    public int TotalVehicles { get; set; }
    public int TotalShipments { get; set; }
    public int OpenShipments { get; set; }
    public int InTransitShipments { get; set; }
    public int CompletedShipments { get; set; }
    public int PendingVerifications { get; set; }
    public int OpenComplaints { get; set; }

    public IReadOnlyList<string> DailyLabels { get; set; } = Array.Empty<string>();
    public IReadOnlyList<int> DailyShipmentCounts { get; set; } = Array.Empty<int>();
    public IReadOnlyList<string> StatusLabels { get; set; } = Array.Empty<string>();
    public IReadOnlyList<int> StatusCounts { get; set; } = Array.Empty<int>();

    public IReadOnlyList<Models.Entities.Driver> PendingDrivers { get; set; } = Array.Empty<Models.Entities.Driver>();
    public IReadOnlyList<Vehicle> PendingVehicles { get; set; } = Array.Empty<Vehicle>();
}

public class VehicleCatalogIndexViewModel
{
    public IReadOnlyList<VehicleType> VehicleTypes { get; set; } = Array.Empty<VehicleType>();
    public IReadOnlyList<VehicleBodyType> BodyTypes { get; set; } = Array.Empty<VehicleBodyType>();
    public IReadOnlyList<LoadCapacity> LoadCapacities { get; set; } = Array.Empty<LoadCapacity>();
}
