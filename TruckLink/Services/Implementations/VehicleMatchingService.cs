using Microsoft.EntityFrameworkCore;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Services.Implementations;

/// <summary>
/// Dịch vụ đối chiếu điều kiện kỹ thuật phương tiện, hạn đăng kiểm, trạng thái vận hành và hạng GPLX tài xế tại tầng Backend.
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
        var today = DateOnly.FromDateTime(DateTime.Today);

        if (vehicle.IsDeleted)
        {
            reasons.Add("Phương tiện đã bị xóa.");
        }

        if (vehicle.VerificationStatus != VehicleVerificationStatus.Verified)
        {
            reasons.Add("Phương tiện chưa được Quản trị viên xác minh.");
        }

        if (!vehicle.IsAvailable || vehicle.OperationalStatus is VehicleOperationalStatus.Maintenance or VehicleOperationalStatus.Inactive)
        {
            reasons.Add(vehicle.OperationalStatus == VehicleOperationalStatus.Maintenance
                ? "Xe đang bảo dưỡng tại xưởng."
                : "Phương tiện đang tạm ngưng hoạt động.");
        }

        if (vehicle.InspectionExpiryDate.HasValue && vehicle.InspectionExpiryDate.Value < today)
        {
            reasons.Add($"Xe đã hết hạn đăng kiểm từ {vehicle.InspectionExpiryDate.Value:dd/MM/yyyy}.");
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

    public DriverLicenseCheckResult CheckDriverLicenseCompatibility(string? licenseClass, Vehicle vehicle)
    {
        var normalized = (licenseClass ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(normalized))
        {
            return new DriverLicenseCheckResult(false, "Tài xế chưa cập nhật hạng GPLX.");
        }

        var requiresFc = vehicle.VehicleType?.SupportsContainer == true
                         || vehicle.VehicleTypeId is 2 or 3
                         || vehicle.ContainerSizeFeet.HasValue;

        if (requiresFc)
        {
            return normalized == "FC"
                ? new DriverLicenseCheckResult(true, null)
                : new DriverLicenseCheckResult(false, $"Xe đầu kéo / Container yêu cầu tài xế có GPLX hạng FC (hiện tại: {normalized}).");
        }

        if (vehicle.PayloadCapacityTons >= 3.5m)
        {
            var ok = normalized is "C" or "D" or "E" or "FC";
            return ok
                ? new DriverLicenseCheckResult(true, null)
                : new DriverLicenseCheckResult(false, $"Xe tải {vehicle.PayloadCapacityTons:0.##} tấn (≥ 3.5T) yêu cầu GPLX hạng C trở lên (hiện tại: {normalized}).");
        }

        var okLight = normalized is "B2" or "C" or "D" or "E" or "FC";
        return okLight
            ? new DriverLicenseCheckResult(true, null)
            : new DriverLicenseCheckResult(false, $"Hạng GPLX '{normalized}' không hợp lệ để lái xe tải nhẹ.");
    }

    public IQueryable<Shipment> FilterCompatibleShipments(IQueryable<Shipment> query, int driverId, int? specificVehicleId = null)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return query.Where(s =>
            s.Requirement != null &&
            _dbContext.Vehicles.Any(v =>
                v.DriverId == driverId &&
                !v.IsDeleted &&
                v.VerificationStatus == VehicleVerificationStatus.Verified &&
                v.OperationalStatus == VehicleOperationalStatus.Ready &&
                v.IsAvailable &&
                (!v.InspectionExpiryDate.HasValue || v.InspectionExpiryDate.Value >= today) &&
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
        var today = DateOnly.FromDateTime(DateTime.Today);
        return await _dbContext.Vehicles
            .AsNoTracking()
            .Where(v =>
                v.Driver != null &&
                !v.IsDeleted &&
                v.VerificationStatus == VehicleVerificationStatus.Verified &&
                v.OperationalStatus == VehicleOperationalStatus.Ready &&
                v.IsAvailable &&
                (!v.InspectionExpiryDate.HasValue || v.InspectionExpiryDate.Value >= today) &&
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
            .Select(v => v.Driver!.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
