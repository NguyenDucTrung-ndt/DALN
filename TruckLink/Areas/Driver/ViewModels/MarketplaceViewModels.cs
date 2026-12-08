using Microsoft.AspNetCore.Mvc.Rendering;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;

namespace TruckLink.Areas.Driver.ViewModels;

public class MarketplaceFilterViewModel
{
    public string? PickupProvince { get; set; }
    public string? DeliveryProvince { get; set; }
    public int? VehicleTypeId { get; set; }
    public int? BodyTypeId { get; set; }
    public decimal? MinPayloadTons { get; set; }
    public decimal? MaxPayloadTons { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public DateTime? PickupDate { get; set; }
    public string? CargoType { get; set; }
    public int? SelectedVehicleId { get; set; }
    public bool OnlyCompatibleWithMyVehicles { get; set; }
    public string SortBy { get; set; } = "newest";

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 9;
    public int TotalCount { get; set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling((double)TotalCount / PageSize));

    public IReadOnlyList<Shipment> Items { get; set; } = Array.Empty<Shipment>();
    public AccountVerificationStatus DriverVerificationStatus { get; set; }
    public int VerifiedVehicleCount { get; set; }

    public IEnumerable<SelectListItem> Provinces { get; set; } = Array.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> VehicleTypes { get; set; } = Array.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> BodyTypes { get; set; } = Array.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> CargoTypes { get; set; } = Array.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> MyVerifiedVehicles { get; set; } = Array.Empty<SelectListItem>();
}

public class MarketplaceShipmentDetailsViewModel
{
    public Shipment Shipment { get; set; } = null!;
    public AccountVerificationStatus DriverVerificationStatus { get; set; }
    public bool DriverIsActive { get; set; }
    public string RowVersionBase64 { get; set; } = string.Empty;
    public IReadOnlyList<DriverVehicleCompatibilityItem> DriverVehicles { get; set; } = Array.Empty<DriverVehicleCompatibilityItem>();
}

public class DriverVehicleCompatibilityItem
{
    public Vehicle Vehicle { get; set; } = null!;
    public bool IsCompatible { get; set; }
    public IReadOnlyList<string> MismatchReasons { get; set; } = Array.Empty<string>();
}
