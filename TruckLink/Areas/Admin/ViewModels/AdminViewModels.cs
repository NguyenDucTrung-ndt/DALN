using TruckLink.Models.Entities;

namespace TruckLink.Areas.Admin.ViewModels;

public class AdminDashboardViewModel
{
    public int SelectedDays { get; set; } = 14;

    public int TotalDrivers { get; set; }
    public int TotalShippers { get; set; }
    public int TotalVehicles { get; set; }
    public int TotalShipments { get; set; }
    public int OpenShipments { get; set; }
    public int InTransitShipments { get; set; }
    public int CompletedShipments { get; set; }
    public int PendingVerifications { get; set; }
    public int OpenComplaints { get; set; }

    public int TodayShipments { get; set; }
    public int VerifiedVehicles { get; set; }
    public int ActiveDrivers { get; set; }
    public int PendingDriversCount { get; set; }
    public int PendingVehiclesCount { get; set; }
    public int DisputedOrCancelledShipments { get; set; }
    public double CompletionRatePercent { get; set; }
    public int? AverageDeliveryMinutes { get; set; }
    public decimal AverageDistanceKm { get; set; }
    public decimal TotalWeightTons { get; set; }
    public decimal TotalVolumeM3 { get; set; }

    public IReadOnlyList<string> DailyLabels { get; set; } = Array.Empty<string>();
    public IReadOnlyList<int> DailyShipmentCounts { get; set; } = Array.Empty<int>();
    public IReadOnlyList<int> DailyCompletedCounts { get; set; } = Array.Empty<int>();
    public IReadOnlyList<int> DailyOpenOrIssueCounts { get; set; } = Array.Empty<int>();
    public IReadOnlyList<string> StatusLabels { get; set; } = Array.Empty<string>();
    public IReadOnlyList<int> StatusCounts { get; set; } = Array.Empty<int>();

    public IReadOnlyList<Shipment> ActiveShipments { get; set; } = Array.Empty<Shipment>();
    public IReadOnlyList<AdminMapMarkerItem> MapMarkers { get; set; } = Array.Empty<AdminMapMarkerItem>();

    public IReadOnlyList<Models.Entities.Driver> PendingDrivers { get; set; } = Array.Empty<Models.Entities.Driver>();
    public IReadOnlyList<Vehicle> PendingVehicles { get; set; } = Array.Empty<Vehicle>();
}

public class AdminMapMarkerItem
{
    public int ShipmentId { get; set; }
    public string ShipmentCode { get; set; } = string.Empty;
    public string? LicensePlate { get; set; }
    public string? DriverName { get; set; }
    public string PickupProvince { get; set; } = string.Empty;
    public string DeliveryProvince { get; set; } = string.Empty;
    public decimal Lat { get; set; }
    public decimal Lng { get; set; }
    public decimal? DeliveryLat { get; set; }
    public decimal? DeliveryLng { get; set; }
    public string StatusGroup { get; set; } = "open";
    public string StatusLabel { get; set; } = string.Empty;
    public decimal? DistanceKm { get; set; }
}

public class AdminSidebarBadgesViewModel
{
    public string CurrentController { get; set; } = string.Empty;
    public bool IsMobile { get; set; }
    public int PendingDriversCount { get; set; }
    public int PendingVehiclesCount { get; set; }
    public int OpenShipmentsCount { get; set; }
    public int OpenComplaintsCount { get; set; }
}

public class VehicleCatalogIndexViewModel
{
    public IReadOnlyList<VehicleType> VehicleTypes { get; set; } = Array.Empty<VehicleType>();
    public IReadOnlyList<VehicleBodyType> BodyTypes { get; set; } = Array.Empty<VehicleBodyType>();
    public IReadOnlyList<LoadCapacity> LoadCapacities { get; set; } = Array.Empty<LoadCapacity>();
}
