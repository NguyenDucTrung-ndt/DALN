using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Services.Implementations;

/// <summary>
/// Dịch vụ điều phối tập trung (Model A): kiểm tra tương thích kỹ thuật, hạng GPLX, bảo trì/đăng kiểm,
/// trùng lịch chạy và xử lý xung đột đồng thời bằng RowVersion + Filtered Unique Index.
/// </summary>
public class DispatchService : IDispatchService
{
    private static readonly ShipmentStatus[] ActiveScheduleStatuses =
    {
        ShipmentStatus.Assigned,
        ShipmentStatus.GoingToPickup,
        ShipmentStatus.PickedUp,
        ShipmentStatus.InTransit,
        ShipmentStatus.Delivered
    };

    private readonly ApplicationDbContext _dbContext;
    private readonly IVehicleMatchingService _matchingService;
    private readonly INotificationService _notificationService;
    private readonly IAuditLogService _auditLogService;

    public DispatchService(
        ApplicationDbContext dbContext,
        IVehicleMatchingService matchingService,
        INotificationService notificationService,
        IAuditLogService auditLogService)
    {
        _dbContext = dbContext;
        _matchingService = matchingService;
        _notificationService = notificationService;
        _auditLogService = auditLogService;
    }

    public async Task<DispatchCandidatesResult> GetEligibleCandidatesAsync(int shipmentId, CancellationToken cancellationToken = default)
    {
        var shipment = await _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.Shipper).ThenInclude(sh => sh.User)
            .Include(s => s.Requirement!).ThenInclude(r => r.RequiredVehicleType)
            .Include(s => s.Requirement!).ThenInclude(r => r.RequiredBodyType)
            .FirstOrDefaultAsync(s => s.Id == shipmentId, cancellationToken);

        if (shipment == null)
        {
            return new DispatchCandidatesResult(false, null, Array.Empty<DispatchVehicleCandidate>(), Array.Empty<DispatchDriverCandidate>());
        }

        // Lấy danh sách xe & tài xế đang có lịch chồng lấn trong khung thời gian của chuyến
        var overlapping = await _dbContext.Shipments
            .AsNoTracking()
            .Where(s => s.Id != shipment.Id &&
                        ActiveScheduleStatuses.Contains(s.Status) &&
                        s.PickupTime < shipment.ExpectedDeliveryTime &&
                        s.ExpectedDeliveryTime > shipment.PickupTime)
            .Select(s => new { s.AssignedVehicleId, s.AssignedDriverId, s.ShipmentCode })
            .ToListAsync(cancellationToken);

        var busyVehicleMap = overlapping
            .Where(x => x.AssignedVehicleId.HasValue)
            .GroupBy(x => x.AssignedVehicleId!.Value)
            .ToDictionary(g => g.Key, g => g.First().ShipmentCode);

        var busyDriverMap = overlapping
            .Where(x => x.AssignedDriverId.HasValue)
            .GroupBy(x => x.AssignedDriverId!.Value)
            .ToDictionary(g => g.Key, g => g.First().ShipmentCode);

        var allVehicles = await _dbContext.Vehicles
            .AsNoTracking()
            .Include(v => v.VehicleType)
            .Include(v => v.BodyType)
            .Include(v => v.Driver!).ThenInclude(d => d.User)
            .Where(v => !v.IsDeleted && v.VerificationStatus == VehicleVerificationStatus.Verified)
            .OrderBy(v => v.LicensePlate)
            .ToListAsync(cancellationToken);

        var vehicleCandidates = allVehicles.Select(v =>
        {
            var reasons = new List<string>();
            if (shipment.Requirement == null)
            {
                reasons.Add("Chuyến hàng thiếu thông tin yêu cầu phương tiện.");
            }
            else
            {
                var match = _matchingService.CheckCompatibility(v, shipment.Requirement);
                reasons.AddRange(match.MismatchReasons);
            }

            if (busyVehicleMap.TryGetValue(v.Id, out var conflictCode))
            {
                reasons.Add($"Xe đang kẹt lịch chạy chuyến {conflictCode}.");
            }

            var sameDepot = string.Equals(v.HomeDepot, shipment.PickupProvince, StringComparison.OrdinalIgnoreCase);
            return new DispatchVehicleCandidate(v, reasons.Count == 0, sameDepot, reasons);
        })
        .OrderByDescending(c => c.IsEligible)
        .ThenByDescending(c => c.SameDepot)
        .ThenBy(c => c.Vehicle.PayloadCapacityTons)
        .ThenBy(c => c.Vehicle.LicensePlate)
        .ToList();

        var today = DateOnly.FromDateTime(DateTime.Today);
        var allDrivers = await _dbContext.Drivers
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Vehicles.Where(v => !v.IsDeleted))
            .Where(d => d.VerificationStatus == AccountVerificationStatus.Verified && d.User.IsActive)
            .OrderBy(d => d.EmployeeCode ?? d.User.FullName)
            .ToListAsync(cancellationToken);

        var driverCandidates = allDrivers.Select(d =>
        {
            var reasons = new List<string>();
            if (d.AvailabilityStatus == DriverAvailabilityStatus.OnLeave)
            {
                reasons.Add("Tài xế đang nghỉ phép.");
            }

            if (d.LicenseExpiryDate.HasValue && d.LicenseExpiryDate.Value < today)
            {
                reasons.Add($"GPLX hết hạn từ {d.LicenseExpiryDate.Value:dd/MM/yyyy}.");
            }

            if (busyDriverMap.TryGetValue(d.Id, out var conflictCode))
            {
                reasons.Add($"Tài xế đang chạy chuyến {conflictCode} trùng lịch.");
            }

            // Kiểm tra hạng GPLX với yêu cầu tối thiểu của chuyến (nếu có thông tin xe)
            if (shipment.Requirement != null)
            {
                var needsFc = shipment.Requirement.RequiredVehicleType.SupportsContainer ||
                              shipment.Requirement.RequiredVehicleTypeId is 2 or 3 ||
                              shipment.Requirement.RequiredContainerSizeFeet.HasValue;
                var cls = (d.LicenseClass ?? string.Empty).Trim().ToUpperInvariant();
                if (needsFc && cls != "FC")
                {
                    reasons.Add($"Đơn Container/Đầu kéo yêu cầu GPLX hạng FC (tài xế: {cls}).");
                }
                else if (shipment.Requirement.MinPayloadTons >= 3.5m && cls is not ("C" or "D" or "E" or "FC"))
                {
                    reasons.Add($"Đơn tải trọng ≥ 3.5T yêu cầu GPLX hạng C trở lên (tài xế: {cls}).");
                }
            }

            var sameDepot = string.Equals(d.BaseDepot, shipment.PickupProvince, StringComparison.OrdinalIgnoreCase);
            return new DispatchDriverCandidate(d, reasons.Count == 0, sameDepot, reasons);
        })
        .OrderByDescending(c => c.IsEligible)
        .ThenByDescending(c => c.SameDepot)
        .ThenBy(c => c.Driver.EmployeeCode ?? c.Driver.User.FullName)
        .ToList();

        return new DispatchCandidatesResult(true, shipment, vehicleCandidates, driverCandidates);
    }

    public async Task<DispatchResult> AssignShipmentAsync(
        int shipmentId,
        int vehicleId,
        int driverId,
        decimal? finalPrice,
        string dispatcherUserId,
        string? dispatchNote,
        byte[]? expectedRowVersion = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dispatcherUserId))
        {
            return new DispatchResult(false, "Thiếu thông tin người điều phối.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var shipment = await _dbContext.Shipments
                .Include(s => s.Requirement)
                .Include(s => s.Shipper)
                .FirstOrDefaultAsync(s => s.Id == shipmentId, cancellationToken);

            if (shipment == null)
            {
                return new DispatchResult(false, "Không tìm thấy đơn vận chuyển.");
            }

            if (shipment.Status != ShipmentStatus.Open)
            {
                return new DispatchResult(false, "Đơn vận chuyển đã được điều phối hoặc đã đóng.");
            }

            if (expectedRowVersion != null && !shipment.RowVersion.SequenceEqual(expectedRowVersion))
            {
                return new DispatchResult(false, "Đơn hàng vừa được người khác cập nhật. Vui lòng tải lại trang.");
            }

            var vehicle = await _dbContext.Vehicles
                .Include(v => v.VehicleType)
                .Include(v => v.BodyType)
                .FirstOrDefaultAsync(v => v.Id == vehicleId && !v.IsDeleted, cancellationToken);

            if (vehicle == null)
            {
                return new DispatchResult(false, "Không tìm thấy phương tiện công ty đã chọn.");
            }

            if (shipment.Requirement == null)
            {
                return new DispatchResult(false, "Đơn hàng thiếu yêu cầu phương tiện.");
            }

            var matchResult = _matchingService.CheckCompatibility(vehicle, shipment.Requirement);
            if (!matchResult.IsCompatible)
            {
                return new DispatchResult(false, string.Join(" ", matchResult.MismatchReasons));
            }

            var driver = await _dbContext.Drivers
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.Id == driverId, cancellationToken);

            if (driver == null || !driver.User.IsActive || driver.VerificationStatus != AccountVerificationStatus.Verified)
            {
                return new DispatchResult(false, "Tài xế không tồn tại hoặc chưa đủ điều kiện công tác.");
            }

            if (driver.AvailabilityStatus == DriverAvailabilityStatus.OnLeave)
            {
                return new DispatchResult(false, $"Tài xế {driver.User.FullName} hiện đang nghỉ phép.");
            }

            var today = DateOnly.FromDateTime(DateTime.Today);
            if (driver.LicenseExpiryDate.HasValue && driver.LicenseExpiryDate.Value < today)
            {
                return new DispatchResult(false, $"GPLX của tài xế {driver.User.FullName} đã hết hạn.");
            }

            var licenseCheck = _matchingService.CheckDriverLicenseCompatibility(driver.LicenseClass, vehicle);
            if (!licenseCheck.IsCompatible)
            {
                return new DispatchResult(false, licenseCheck.Reason ?? "Hạng GPLX không phù hợp với phương tiện đã chọn.");
            }

            // Kiểm tra trùng lịch chạy cho cả xe và tài xế
            var vehicleOverlap = await _dbContext.Shipments
                .AsNoTracking()
                .Where(s => s.Id != shipment.Id &&
                            s.AssignedVehicleId == vehicle.Id &&
                            ActiveScheduleStatuses.Contains(s.Status) &&
                            s.PickupTime < shipment.ExpectedDeliveryTime &&
                            s.ExpectedDeliveryTime > shipment.PickupTime)
                .Select(s => s.ShipmentCode)
                .FirstOrDefaultAsync(cancellationToken);

            if (!string.IsNullOrEmpty(vehicleOverlap))
            {
                return new DispatchResult(false, $"Xe {vehicle.LicensePlate} đang có lịch trùng với chuyến {vehicleOverlap}.");
            }

            var driverOverlap = await _dbContext.Shipments
                .AsNoTracking()
                .Where(s => s.Id != shipment.Id &&
                            s.AssignedDriverId == driver.Id &&
                            ActiveScheduleStatuses.Contains(s.Status) &&
                            s.PickupTime < shipment.ExpectedDeliveryTime &&
                            s.ExpectedDeliveryTime > shipment.PickupTime)
                .Select(s => s.ShipmentCode)
                .FirstOrDefaultAsync(cancellationToken);

            if (!string.IsNullOrEmpty(driverOverlap))
            {
                return new DispatchResult(false, $"Tài xế {driver.User.FullName} đang có lịch trùng với chuyến {driverOverlap}.");
            }

            var now = DateTime.UtcNow;
            var agreedPrice = finalPrice.HasValue && finalPrice.Value > 0 ? finalPrice.Value : shipment.OfferedPrice;

            var booking = new Booking
            {
                ShipmentId = shipment.Id,
                DriverId = driver.Id,
                VehicleId = vehicle.Id,
                AcceptedPrice = agreedPrice,
                Status = BookingStatus.Active,
                BookedAt = now,
                AssignedByUserId = dispatcherUserId,
                DispatchNote = string.IsNullOrWhiteSpace(dispatchNote) ? null : dispatchNote.Trim()
            };

            shipment.AssignedDriverId = driver.Id;
            shipment.AssignedVehicleId = vehicle.Id;
            shipment.AssignedAt = now;
            shipment.FinalPrice = agreedPrice;
            shipment.Status = ShipmentStatus.Assigned;
            shipment.UpdatedAt = now;

            // Nếu chuyến khởi hành trong 12h tới, đánh dấu trạng thái thực tế OnTrip ngay
            if (shipment.PickupTime <= now.AddHours(12))
            {
                vehicle.OperationalStatus = VehicleOperationalStatus.OnTrip;
                vehicle.UpdatedAt = now;
                driver.AvailabilityStatus = DriverAvailabilityStatus.OnTrip;
                driver.UpdatedAt = now;
            }

            _dbContext.Bookings.Add(booking);
            _dbContext.ShipmentStatusHistories.Add(new ShipmentStatusHistory
            {
                ShipmentId = shipment.Id,
                ChangedByUserId = dispatcherUserId,
                OldStatus = ShipmentStatus.Open,
                NewStatus = ShipmentStatus.Assigned,
                Note = $"Điều phối viên phân công xe {vehicle.LicensePlate} và tài xế {driver.User.FullName} ({driver.EmployeeCode ?? "NV"})."
                       + (string.IsNullOrWhiteSpace(dispatchNote) ? string.Empty : $" Ghi chú: {dispatchNote.Trim()}"),
                ChangedAt = now
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await _auditLogService.LogAsync(
                dispatcherUserId,
                "DispatchAssign",
                nameof(Shipment),
                shipment.Id.ToString(),
                ShipmentStatus.Open.ToString(),
                ShipmentStatus.Assigned.ToString(),
                $"Xe {vehicle.LicensePlate}, Tài xế {driver.User.FullName}, Giá {agreedPrice:N0}",
                ipAddress: null);

            await _notificationService.CreateAndSendAsync(
                driver.UserId,
                $"Lệnh điều xe mới: {shipment.ShipmentCode}",
                $"Bạn được điều phối lái xe {vehicle.LicensePlate} tuyến {shipment.PickupProvince} → {shipment.DeliveryProvince}.",
                NotificationType.BookingAccepted,
                nameof(Shipment),
                shipment.Id,
                $"/Driver/Trips/Details/{shipment.Id}",
                cancellationToken);

            await _notificationService.CreateAndSendAsync(
                shipment.Shipper.UserId,
                $"Đơn {shipment.ShipmentCode} đã được điều xe",
                $"Công ty đã phân công tài xế {driver.User.FullName} cùng xe {vehicle.LicensePlate} phục vụ đơn hàng của bạn.",
                NotificationType.BookingAccepted,
                nameof(Shipment),
                shipment.Id,
                $"/Shipper/Shipments/Details/{shipment.Id}",
                cancellationToken);

            return new DispatchResult(
                true,
                $"Đã điều phối thành công xe {vehicle.LicensePlate} và tài xế {driver.User.FullName} cho đơn {shipment.ShipmentCode}.",
                booking.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new DispatchResult(false, "Đơn hàng vừa được cập nhật đồng thời bởi một điều phối viên khác.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
        {
            await transaction.RollbackAsync(cancellationToken);
            return new DispatchResult(false, "Đơn hàng này đã có lệnh điều xe hợp lệ.");
        }
    }

    public async Task<DispatchResult> DriverConfirmAssignmentAsync(
        int shipmentId,
        string driverUserId,
        CancellationToken cancellationToken = default)
    {
        var shipment = await _dbContext.Shipments
            .Include(s => s.AssignedDriver).ThenInclude(d => d!.User)
            .Include(s => s.Bookings)
            .FirstOrDefaultAsync(s => s.Id == shipmentId, cancellationToken);

        if (shipment == null)
        {
            return new DispatchResult(false, "Không tìm thấy chuyến hàng.");
        }

        if (shipment.AssignedDriver == null || shipment.AssignedDriver.UserId != driverUserId)
        {
            return new DispatchResult(false, "Bạn không phải tài xế được giao lệnh điều xe này.");
        }

        if (shipment.Status != ShipmentStatus.Assigned)
        {
            return new DispatchResult(false, "Chuyến hàng không còn ở trạng thái chờ xác nhận nhận lệnh.");
        }

        var activeBooking = shipment.Bookings.FirstOrDefault(b => b.Status == BookingStatus.Active);
        if (activeBooking == null)
        {
            return new DispatchResult(false, "Không tìm thấy lệnh điều xe đang hiệu lực.");
        }

        if (activeBooking.DriverConfirmedAt.HasValue)
        {
            return new DispatchResult(true, "Bạn đã xác nhận nhận lệnh điều xe trước đó.");
        }

        var now = DateTime.UtcNow;
        activeBooking.DriverConfirmedAt = now;
        _dbContext.ShipmentStatusHistories.Add(new ShipmentStatusHistory
        {
            ShipmentId = shipment.Id,
            ChangedByUserId = driverUserId,
            OldStatus = ShipmentStatus.Assigned,
            NewStatus = ShipmentStatus.Assigned,
            Note = $"Tài xế {shipment.AssignedDriver.User.FullName} đã xác nhận tiếp nhận lệnh điều xe.",
            ChangedAt = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(activeBooking.AssignedByUserId))
        {
            await _notificationService.CreateAndSendAsync(
                activeBooking.AssignedByUserId,
                $"Tài xế đã xác nhận lệnh {shipment.ShipmentCode}",
                $"{shipment.AssignedDriver.User.FullName} đã nhận lệnh điều xe và chuẩn bị khởi hành.",
                NotificationType.StatusUpdated,
                nameof(Shipment),
                shipment.Id,
                $"/Admin/Shipments/Details/{shipment.Id}",
                cancellationToken);
        }

        return new DispatchResult(true, $"Đã xác nhận tiếp nhận lệnh điều xe {shipment.ShipmentCode}.");
    }
}
