using TruckLink.Models.Enums;

namespace TruckLink.Models.Entities;

/// <summary>
/// Phương tiện vận tải thuộc sở hữu đội xe công ty.
/// DriverId thể hiện tài xế phụ trách chính (tùy chọn; null nếu là xe dự phòng dùng chung).
/// Quản lý tách biệt loại xe, tải trọng, kiểu thùng và quy cách Container 20ft/40ft.
/// </summary>
public class Vehicle
{
    public int Id { get; set; }
    public int? DriverId { get; set; }
    public string LicensePlate { get; set; } = string.Empty;
    public int VehicleTypeId { get; set; }
    public int BodyTypeId { get; set; }
    public int? LoadCapacityId { get; set; }
    public decimal PayloadCapacityTons { get; set; }
    public int? ContainerSizeFeet { get; set; }
    public decimal? LengthMeters { get; set; }
    public decimal? WidthMeters { get; set; }
    public decimal? HeightMeters { get; set; }
    public decimal? CargoVolumeM3 { get; set; }
    public string? Brand { get; set; }
    public int? ManufactureYear { get; set; }
    public string? VehicleImageUrl { get; set; }
    public string? RegistrationCertUrl { get; set; }
    public string? InspectionCertUrl { get; set; }
    public DateOnly? InspectionExpiryDate { get; set; }
    public VehicleVerificationStatus VerificationStatus { get; set; } = VehicleVerificationStatus.Pending;
    public VehicleOperationalStatus OperationalStatus { get; set; } = VehicleOperationalStatus.Ready;
    public string? HomeDepot { get; set; }
    public int CurrentOdometerKm { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public string? VerifiedByUserId { get; set; }
    public bool IsAvailable { get; set; } = true;
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Driver? Driver { get; set; }
    public VehicleType VehicleType { get; set; } = null!;
    public VehicleBodyType BodyType { get; set; } = null!;
    public LoadCapacity? LoadCapacity { get; set; }
    public ApplicationUser? VerifiedByUser { get; set; }
    public ICollection<DriverDocument> Documents { get; set; } = new List<DriverDocument>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<Shipment> AssignedShipments { get; set; } = new List<Shipment>();
    public ICollection<VehicleMaintenance> Maintenances { get; set; } = new List<VehicleMaintenance>();
}
