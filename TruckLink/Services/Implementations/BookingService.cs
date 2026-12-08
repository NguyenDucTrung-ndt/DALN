using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Services.Implementations;

/// <summary>
/// Dịch vụ nhận chuyến theo mô hình First-Come, First-Served (FCFS) có Transaction, RowVersion và bảo vệ Unique Index.
/// </summary>
public class BookingService : IBookingService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IVehicleMatchingService _matchingService;
    private readonly INotificationService _notificationService;
    private readonly ILogger<BookingService> _logger;

    public BookingService(
        ApplicationDbContext dbContext,
        IVehicleMatchingService matchingService,
        INotificationService notificationService,
        ILogger<BookingService> logger)
    {
        _dbContext = dbContext;
        _matchingService = matchingService;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task<BookingAcceptResult> AcceptShipmentAsync(
        int shipmentId,
        int vehicleId,
        string driverUserId,
        byte[]? expectedRowVersion = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var driver = await _dbContext.Drivers
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.UserId == driverUserId, cancellationToken);

            if (driver == null)
            {
                return new BookingAcceptResult(false, "Không tìm thấy hồ sơ tài xế hợp lệ.");
            }

            if (!driver.User.IsActive || driver.VerificationStatus == AccountVerificationStatus.Suspended)
            {
                return new BookingAcceptResult(false, "Tài khoản tài xế đang bị khóa, không thể nhận chuyến.");
            }

            if (driver.VerificationStatus != AccountVerificationStatus.Verified)
            {
                return new BookingAcceptResult(false, "Tài khoản tài xế chưa được Quản trị viên xác minh.");
            }

            var vehicle = await _dbContext.Vehicles
                .FirstOrDefaultAsync(v => v.Id == vehicleId && !v.IsDeleted, cancellationToken);

            if (vehicle == null || vehicle.DriverId != driver.Id)
            {
                return new BookingAcceptResult(false, "Bạn không sở hữu phương tiện này hoặc phương tiện không tồn tại.");
            }

            if (vehicle.VerificationStatus != VehicleVerificationStatus.Verified)
            {
                return new BookingAcceptResult(false, "Phương tiện được chọn chưa được xác minh hoặc đang bị khóa.");
            }

            if (!vehicle.IsAvailable)
            {
                return new BookingAcceptResult(false, "Phương tiện đang ở trạng thái tạm nghỉ, vui lòng bật sẵn sàng.");
            }

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

            var shipment = await _dbContext.Shipments
                .Include(s => s.Requirement)
                .Include(s => s.Shipper)
                .FirstOrDefaultAsync(s => s.Id == shipmentId, cancellationToken);

            if (shipment == null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new BookingAcceptResult(false, "Chuyến hàng không tồn tại.");
            }

            if (shipment.Status == ShipmentStatus.Cancelled)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new BookingAcceptResult(false, "Chuyến hàng này đã bị hủy.");
            }

            if (shipment.Status != ShipmentStatus.Open || shipment.AssignedDriverId.HasValue)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new BookingAcceptResult(false, "Rất tiếc, chuyến hàng này đã có tài xế khác nhận.");
            }

            if (shipment.Requirement == null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new BookingAcceptResult(false, "Chuyến hàng thiếu cấu hình yêu cầu phương tiện.");
            }

            var match = _matchingService.CheckCompatibility(vehicle, shipment.Requirement);
            if (!match.IsCompatible)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new BookingAcceptResult(false, $"Phương tiện không phù hợp: {string.Join(" ", match.MismatchReasons)}");
            }

            if (expectedRowVersion is { Length: > 0 })
            {
                _dbContext.Entry(shipment).Property(s => s.RowVersion).OriginalValue = expectedRowVersion;
            }

            var now = DateTime.UtcNow;
            shipment.AssignedDriverId = driver.Id;
            shipment.AssignedVehicleId = vehicle.Id;
            shipment.Status = ShipmentStatus.Assigned;
            shipment.AssignedAt = now;
            shipment.UpdatedAt = now;

            var booking = new Booking
            {
                ShipmentId = shipment.Id,
                DriverId = driver.Id,
                VehicleId = vehicle.Id,
                AcceptedPrice = shipment.OfferedPrice,
                Status = BookingStatus.Active,
                BookedAt = now
            };

            _dbContext.Bookings.Add(booking);
            _dbContext.ShipmentStatusHistories.Add(new ShipmentStatusHistory
            {
                ShipmentId = shipment.Id,
                ChangedByUserId = driverUserId,
                OldStatus = ShipmentStatus.Open,
                NewStatus = ShipmentStatus.Assigned,
                Note = $"Tài xế {driver.User.FullName} đã nhận chuyến bằng xe {vehicle.LicensePlate}.",
                ChangedAt = now
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await _notificationService.CreateAndSendAsync(
                shipment.Shipper.UserId,
                $"Chuyến {shipment.ShipmentCode} đã có tài xế nhận",
                $"Tài xế đã nhận vận chuyển lô hàng {shipment.CargoName} ({shipment.PickupProvince} → {shipment.DeliveryProvince}). Vui lòng xem chi tiết chuyến để liên hệ.",
                NotificationType.BookingAccepted,
                nameof(Shipment),
                shipment.Id,
                $"/Shipper/Shipments/Details/{shipment.Id}",
                cancellationToken);

            return new BookingAcceptResult(true, $"Nhận chuyến {shipment.ShipmentCode} thành công.", booking.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new BookingAcceptResult(false, "Chuyến hàng vừa được một tài xế khác nhận trước đó. Vui lòng chọn chuyến khác.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
        {
            return new BookingAcceptResult(false, "Chuyến hàng đã có tài xế nhận trước đó (FCFS).");
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "Lỗi kết nối SQL Server khi nhận chuyến {ShipmentId}", shipmentId);
            return new BookingAcceptResult(false, "Lỗi kết nối cơ sở dữ liệu khi xử lý nhận chuyến. Vui lòng thử lại.");
        }
    }
}
