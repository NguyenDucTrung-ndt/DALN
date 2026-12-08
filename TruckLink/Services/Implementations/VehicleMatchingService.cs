using Microsoft.EntityFrameworkCore;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Services.Implementations;

/// <summary>
/// Dịch vụ đối chiếu điều kiện kỹ thuật phương tiện với yêu cầu chuyến hàng tại tầng Backend (BR-07).
/// </summary>
public class VehicleMatchingService : IVehicleMatchingService
{
    private readonly ApplicationDbContext _dbContext;

    public VehicleMatchingService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public VehicleMatchResult CheckCompatibility(Vehicle vehicle, ShipmentRequirement requirement)
    {
        var reasons = new List<string>();

        if (vehicle.IsDeleted)
        {
            reasons.Add("Phương tiện đã bị xóa.");
        }

        if (vehicle.VerificationStatus != VehicleVerificationStatus.Verified)
        {
            reasons.Add("Phương tiện chưa được Quản trị viên xác minh.");
        }

        if (!vehicle.IsAvailable)
        {
            reasons.Add("Phương tiện đang ở trạng thái tạm nghỉ.");
        }

        if (vehicle.VehicleTypeId != requirement.RequiredVehicleTypeId)
        {
            reasons.Add("Không đúng loại phương tiện yêu cầu.");
        }

        if (requirement.RequiredBodyTypeId.HasValue && vehicle.BodyTypeId != requirement.RequiredBodyTypeId.Value)
        {
            reasons.Add("Không đúng kiểu thùng xe yêu cầu.");
        }

        if (vehicle.PayloadCapacityTons < requirement.MinPayloadTons)
        {
            reasons.Add($"Tải trọng xe ({vehicle.PayloadCapacityTons:0.##} tấn) nhỏ hơn mức tối thiểu ({requirement.MinPayloadTons:0.##} tấn).");
        }

        if (requirement.RequiredContainerSizeFeet.HasValue &&
            vehicle.ContainerSizeFeet != requirement.RequiredContainerSizeFeet.Value)
        {
            reasons.Add($"Yêu cầu Container {requirement.RequiredContainerSizeFeet} feet.");
        }

        if (requirement.MinLengthMeters.HasValue &&
            (!vehicle.LengthMeters.HasValue || vehicle.LengthMeters.Value < requirement.MinLengthMeters.Value))
        {
            reasons.Add($"Chiều dài thùng phải đạt tối thiểu {requirement.MinLengthMeters.Value:0.##}m.");
        }

        if (requirement.MinWidthMeters.HasValue &&
            (!vehicle.WidthMeters.HasValue || vehicle.WidthMeters.Value < requirement.MinWidthMeters.Value))
        {
            reasons.Add($"Chiều rộng thùng phải đạt tối thiểu {requirement.MinWidthMeters.Value:0.##}m.");
        }

        if (requirement.MinHeightMeters.HasValue &&
            (!vehicle.HeightMeters.HasValue || vehicle.HeightMeters.Value < requirement.MinHeightMeters.Value))
        {
            reasons.Add($"Chiều cao thùng phải đạt tối thiểu {requirement.MinHeightMeters.Value:0.##}m.");
        }

        if (requirement.MinVolumeM3.HasValue &&
            (!vehicle.CargoVolumeM3.HasValue || vehicle.CargoVolumeM3.Value < requirement.MinVolumeM3.Value))
        {
            reasons.Add($"Thể tích thùng phải đạt tối thiểu {requirement.MinVolumeM3.Value:0.##} m³.");
        }

        return new VehicleMatchResult(reasons.Count == 0, reasons);
    }

    public IQueryable<Shipment> FilterCompatibleShipments(IQueryable<Shipment> query, int driverId, int? specificVehicleId = null)
    {
        return query.Where(s =>
            s.Requirement != null &&
            _dbContext.Vehicles.Any(v =>
                v.DriverId == driverId &&
                !v.IsDeleted &&
                v.VerificationStatus == VehicleVerificationStatus.Verified &&
                v.IsAvailable &&
                (!specificVehicleId.HasValue || v.Id == specificVehicleId.Value) &&
                v.VehicleTypeId == s.Requirement.RequiredVehicleTypeId &&
                (!s.Requirement.RequiredBodyTypeId.HasValue || v.BodyTypeId == s.Requirement.RequiredBodyTypeId.Value) &&
                v.PayloadCapacityTons >= s.Requirement.MinPayloadTons &&
                (!s.Requirement.RequiredContainerSizeFeet.HasValue || v.ContainerSizeFeet == s.Requirement.RequiredContainerSizeFeet.Value) &&
                (!s.Requirement.MinLengthMeters.HasValue || (v.LengthMeters.HasValue && v.LengthMeters.Value >= s.Requirement.MinLengthMeters.Value)) &&
                (!s.Requirement.MinWidthMeters.HasValue || (v.WidthMeters.HasValue && v.WidthMeters.Value >= s.Requirement.MinWidthMeters.Value)) &&
                (!s.Requirement.MinHeightMeters.HasValue || (v.HeightMeters.HasValue && v.HeightMeters.Value >= s.Requirement.MinHeightMeters.Value)) &&
                (!s.Requirement.MinVolumeM3.HasValue || (v.CargoVolumeM3.HasValue && v.CargoVolumeM3.Value >= s.Requirement.MinVolumeM3.Value))));
    }

    public async Task<IReadOnlyList<string>> FindMatchingDriverUserIdsAsync(
        ShipmentRequirement requirement,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Vehicles
            .AsNoTracking()
            .Where(v =>
                !v.IsDeleted &&
                v.VerificationStatus == VehicleVerificationStatus.Verified &&
                v.IsAvailable &&
                v.Driver.VerificationStatus == AccountVerificationStatus.Verified &&
                v.Driver.User.IsActive &&
                v.VehicleTypeId == requirement.RequiredVehicleTypeId &&
                (!requirement.RequiredBodyTypeId.HasValue || v.BodyTypeId == requirement.RequiredBodyTypeId.Value) &&
                v.PayloadCapacityTons >= requirement.MinPayloadTons &&
                (!requirement.RequiredContainerSizeFeet.HasValue || v.ContainerSizeFeet == requirement.RequiredContainerSizeFeet.Value) &&
                (!requirement.MinLengthMeters.HasValue || (v.LengthMeters.HasValue && v.LengthMeters.Value >= requirement.MinLengthMeters.Value)) &&
                (!requirement.MinWidthMeters.HasValue || (v.WidthMeters.HasValue && v.WidthMeters.Value >= requirement.MinWidthMeters.Value)) &&
                (!requirement.MinHeightMeters.HasValue || (v.HeightMeters.HasValue && v.HeightMeters.Value >= requirement.MinHeightMeters.Value)) &&
                (!requirement.MinVolumeM3.HasValue || (v.CargoVolumeM3.HasValue && v.CargoVolumeM3.Value >= requirement.MinVolumeM3.Value)))
            .Select(v => v.Driver.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
