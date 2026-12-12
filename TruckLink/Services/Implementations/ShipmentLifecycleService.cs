using Microsoft.EntityFrameworkCore;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Helpers;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Services.Implementations;

/// <summary>
/// Quản lý chuyển đổi vòng đời 9 trạng thái chuyến hàng theo ma trận BR-09.
/// </summary>
public class ShipmentLifecycleService : IShipmentLifecycleService
{
    private static readonly Dictionary<ShipmentStatus, ShipmentStatus> DriverNextStateMap = new()
    {
        [ShipmentStatus.Assigned] = ShipmentStatus.GoingToPickup,
        [ShipmentStatus.GoingToPickup] = ShipmentStatus.PickedUp,
        [ShipmentStatus.PickedUp] = ShipmentStatus.InTransit,
        [ShipmentStatus.InTransit] = ShipmentStatus.Delivered
    };

    private static readonly HashSet<ShipmentStatus> DisputableStatuses = new()
    {
        ShipmentStatus.Assigned,
        ShipmentStatus.GoingToPickup,
        ShipmentStatus.PickedUp,
        ShipmentStatus.InTransit,
        ShipmentStatus.Delivered
    };

    private readonly ApplicationDbContext _dbContext;
    private readonly IFileStorageService _fileStorageService;
    private readonly INotificationService _notificationService;
    private readonly IPricingService _pricingService;

    public ShipmentLifecycleService(
        ApplicationDbContext dbContext,
        IFileStorageService fileStorageService,
        INotificationService notificationService,
        IPricingService pricingService)
    {
        _dbContext = dbContext;
        _fileStorageService = fileStorageService;
        _notificationService = notificationService;
        _pricingService = pricingService;
    }

    public async Task<LifecycleResult> DriverAdvanceStatusAsync(
        int shipmentId,
        string driverUserId,
        ShipmentStatus targetStatus,
        string? note,
        IFormFile? proofImage = null,
        CancellationToken cancellationToken = default)
    {
        var shipment = await _dbContext.Shipments
            .Include(s => s.AssignedDriver)
            .Include(s => s.AssignedVehicle)
            .Include(s => s.Shipper)
            .Include(s => s.Requirement)
            .FirstOrDefaultAsync(s => s.Id == shipmentId, cancellationToken);

        if (shipment == null)
        {
            return new LifecycleResult(false, "Không tìm thấy chuyến hàng.");
        }

        if (shipment.AssignedDriver == null || shipment.AssignedDriver.UserId != driverUserId)
        {
            return new LifecycleResult(false, "Chỉ tài xế được gán cho chuyến mới có quyền cập nhật quá trình vận chuyển.");
        }

        if (!DriverNextStateMap.TryGetValue(shipment.Status, out var expectedNext) || expectedNext != targetStatus)
        {
            var (_, curLabel) = ShipmentStatusHelper.GetBadge(shipment.Status);
            var (_, tgtLabel) = ShipmentStatusHelper.GetBadge(targetStatus);
            return new LifecycleResult(false, $"Không thể chuyển trạng thái từ '{curLabel}' sang '{tgtLabel}'.");
        }

        string? proofUrl = null;
        if (proofImage != null && proofImage.Length > 0)
        {
            try
            {
                proofUrl = await _fileStorageService.SavePublicImageAsync(proofImage, "proofs", cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                return new LifecycleResult(false, ex.Message);
            }
        }

        var oldStatus = shipment.Status;
        var now = DateTime.UtcNow;

        shipment.Status = targetStatus;
        shipment.UpdatedAt = now;

        SlaEvaluationResult? slaResult = null;
        if (targetStatus == ShipmentStatus.GoingToPickup)
        {
            if (shipment.AssignedVehicle != null && shipment.AssignedVehicle.OperationalStatus != VehicleOperationalStatus.Maintenance)
            {
                shipment.AssignedVehicle.OperationalStatus = VehicleOperationalStatus.OnTrip;
                shipment.AssignedVehicle.UpdatedAt = now;
            }
            if (shipment.AssignedDriver != null && shipment.AssignedDriver.AvailabilityStatus != DriverAvailabilityStatus.OnLeave)
            {
                shipment.AssignedDriver.AvailabilityStatus = DriverAvailabilityStatus.OnTrip;
                shipment.AssignedDriver.UpdatedAt = now;
            }
        }
        else if (targetStatus == ShipmentStatus.Delivered)
        {
            shipment.DeliveredAt = now;

            var rule = shipment.Requirement != null
                ? await _pricingService.FindBestRuleAsync(
                    shipment.Requirement.RequiredVehicleTypeId,
                    shipment.Requirement.RequiredBodyTypeId,
                    shipment.Requirement.MinPayloadTons,
                    cancellationToken)
                : null;

            var baseFreight = shipment.FinalPrice ?? shipment.OfferedPrice;
            slaResult = DeliverySlaHelper.Evaluate(
                shipment.ExpectedDeliveryTime,
                now,
                baseFreight,
                rule?.EarlyBonusPercentPerHour ?? DeliverySlaHelper.DefaultEarlyBonusPercentPerHour,
                rule?.EarlyBonusMaxPercent ?? DeliverySlaHelper.DefaultEarlyBonusMaxPercent,
                rule?.LateReviewThresholdHours ?? DeliverySlaHelper.DefaultLateReviewThresholdHours,
                rule?.LatePenaltyPerHour ?? DeliverySlaHelper.DefaultLatePenaltyPerHour);

            shipment.SlaStatus = slaResult.SlaStatus;
            shipment.SlaDiffMinutes = slaResult.DiffMinutes;
            shipment.EarlyHours = slaResult.EarlyHours;
            shipment.EarlyBonusPercent = slaResult.EarlyBonusPercent;
            shipment.EarlyDeliveryBonus = slaResult.EarlyDeliveryBonus;
            shipment.EarlyInvoiceDiscount = slaResult.EarlyInvoiceDiscount;
            shipment.LateHours = slaResult.LateHours;
            shipment.LateDeliveryPenalty = slaResult.LateDeliveryPenalty;

            await ReleaseFleetIfIdleAsync(shipment, now, cancellationToken);
        }

        var (_, newLabel) = ShipmentStatusHelper.GetBadge(targetStatus);
        var effectiveNote = string.IsNullOrWhiteSpace(note)
            ? $"Tài xế cập nhật trạng thái: {newLabel}."
            : note.Trim();
        if (slaResult != null)
        {
            effectiveNote = $"{effectiveNote} {slaResult.SummaryNote}";
        }
        if (effectiveNote.Length > 1000)
        {
            effectiveNote = effectiveNote[..1000];
        }

        _dbContext.ShipmentStatusHistories.Add(new ShipmentStatusHistory
        {
            ShipmentId = shipment.Id,
            ChangedByUserId = driverUserId,
            OldStatus = oldStatus,
            NewStatus = targetStatus,
            Note = effectiveNote,
            ProofImageUrl = proofUrl,
            ChangedAt = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _notificationService.CreateAndSendAsync(
            shipment.Shipper.UserId,
            $"Cập nhật chuyến {shipment.ShipmentCode}: {newLabel}",
            effectiveNote,
            NotificationType.StatusUpdated,
            nameof(Shipment),
            shipment.Id,
            $"/Shipper/Shipments/Details/{shipment.Id}",
            cancellationToken);

        if (slaResult != null && slaResult.SlaStatus is DeliverySlaStatus.LateUnderReview or DeliverySlaStatus.LatePenalized)
        {
            var staffRoleNames = new[] { AppRoles.Dispatcher, AppRoles.Admin };
            var staffIds = await _dbContext.UserRoles
                .Join(_dbContext.Roles.Where(r => r.Name != null && staffRoleNames.Contains(r.Name)),
                    ur => ur.RoleId,
                    r => r.Id,
                    (ur, _) => ur.UserId)
                .Join(_dbContext.Users.Where(u => u.IsActive),
                    uid => uid,
                    u => u.Id,
                    (uid, _) => uid)
                .Distinct()
                .ToListAsync(cancellationToken);

            var slaTitle = slaResult.SlaStatus == DeliverySlaStatus.LateUnderReview
                ? $"Cần xem xét giao trễ ≤3h: {shipment.ShipmentCode}"
                : $"Chuyến giao quá hạn >3h: {shipment.ShipmentCode}";

            foreach (var staffId in staffIds)
            {
                await _notificationService.CreateAndSendAsync(
                    staffId,
                    slaTitle,
                    slaResult.SummaryNote,
                    NotificationType.System,
                    nameof(Shipment),
                    shipment.Id,
                    "/Admin/Finance/SlaReviews",
                    cancellationToken);
            }
        }

        return new LifecycleResult(true, $"Đã cập nhật trạng thái chuyến sang '{newLabel}'.");
    }

    public async Task<LifecycleResult> ShipperConfirmCompletedAsync(
        int shipmentId,
        string shipperUserId,
        string? note = null,
        CancellationToken cancellationToken = default)
    {
        var shipment = await _dbContext.Shipments
            .Include(s => s.Shipper)
            .Include(s => s.AssignedDriver)
            .Include(s => s.AssignedVehicle)
            .Include(s => s.Bookings)
            .Include(s => s.Invoice)
            .FirstOrDefaultAsync(s => s.Id == shipmentId, cancellationToken);

        if (shipment == null)
        {
            return new LifecycleResult(false, "Không tìm thấy chuyến hàng.");
        }

        if (shipment.Shipper.UserId != shipperUserId)
        {
            return new LifecycleResult(false, "Bạn không phải chủ sở hữu chuyến hàng này.");
        }

        if (shipment.Status != ShipmentStatus.Delivered)
        {
            return new LifecycleResult(false, "Chỉ có thể xác nhận hoàn thành sau khi tài xế đã báo Đã giao hàng.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        var now = DateTime.UtcNow;

        shipment.Status = ShipmentStatus.Completed;
        shipment.CompletedAt = now;
        shipment.UpdatedAt = now;

        foreach (var activeBooking in shipment.Bookings.Where(b => b.Status == BookingStatus.Active))
        {
            activeBooking.Status = BookingStatus.Completed;
            activeBooking.CompletedAt = now;
        }

        if (shipment.AssignedDriver != null)
        {
            shipment.AssignedDriver.CompletedTripsCount += 1;
            shipment.AssignedDriver.UpdatedAt = now;
        }

        await ReleaseFleetIfIdleAsync(shipment, now, cancellationToken);

        // Tự động phát hành Hóa đơn công nợ khi chuyến hoàn thành (khách chỉ trả cước giao hàng, trừ ưu đãi giao sớm nếu có)
        if (shipment.Invoice == null)
        {
            var baseFreight = shipment.FinalPrice ?? shipment.OfferedPrice;
            var earlyDiscount = shipment.SlaStatus == DeliverySlaStatus.Early ? shipment.EarlyInvoiceDiscount : 0m;
            var finalAmount = Math.Max(1_000m, baseFreight - earlyDiscount);
            var invoiceNote = earlyDiscount > 0
                ? $"Hóa đơn tự động cho đơn {shipment.ShipmentCode} (Cước {baseFreight:N0} VNĐ - Giảm giao sớm {shipment.EarlyBonusPercent:0.#}% = {earlyDiscount:N0} VNĐ)."
                : $"Hóa đơn vận chuyển tự động cho đơn {shipment.ShipmentCode}.";

            _dbContext.Invoices.Add(new Invoice
            {
                InvoiceNumber = $"INV-{now:yyyyMM}-{shipment.Id:D4}",
                ShipmentId = shipment.Id,
                ShipperId = shipment.ShipperId,
                BaseFreightAmount = baseFreight,
                EarlyDiscountAmount = earlyDiscount,
                Amount = finalAmount,
                PaidAmount = 0m,
                Status = PaymentStatus.Unpaid,
                IssuedAt = now,
                DueDate = now.AddDays(15),
                Note = invoiceNote
            });
        }

        _dbContext.ShipmentStatusHistories.Add(new ShipmentStatusHistory
        {
            ShipmentId = shipment.Id,
            ChangedByUserId = shipperUserId,
            OldStatus = ShipmentStatus.Delivered,
            NewStatus = ShipmentStatus.Completed,
            Note = string.IsNullOrWhiteSpace(note) ? "Chủ hàng đã xác nhận nghiệm thu hoàn thành chuyến hàng." : note.Trim(),
            ChangedAt = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        if (shipment.AssignedDriver != null)
        {
            await _notificationService.CreateAndSendAsync(
                shipment.AssignedDriver.UserId,
                $"Chuyến {shipment.ShipmentCode} đã hoàn thành",
                "Chủ hàng đã xác nhận hoàn thành chuyến vận chuyển. Cảm ơn bạn đã đồng hành cùng TruckLink.",
                NotificationType.StatusUpdated,
                nameof(Shipment),
                shipment.Id,
                $"/Driver/Trips/Details/{shipment.Id}",
                cancellationToken);
        }

        return new LifecycleResult(true, $"Đã xác nhận hoàn thành chuyến {shipment.ShipmentCode}.");
    }

    public async Task<LifecycleResult> ReportDisputeAsync(
        int shipmentId,
        string reporterUserId,
        ComplaintCategory category,
        string title,
        string description,
        IFormFile? evidenceImage = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(description))
        {
            return new LifecycleResult(false, "Vui lòng nhập đầy đủ tiêu đề và mô tả sự cố/khiếu nại.");
        }

        var shipment = await _dbContext.Shipments
            .Include(s => s.Shipper)
            .Include(s => s.AssignedDriver)
            .FirstOrDefaultAsync(s => s.Id == shipmentId, cancellationToken);

        if (shipment == null)
        {
            return new LifecycleResult(false, "Không tìm thấy chuyến hàng.");
        }

        var isShipper = shipment.Shipper.UserId == reporterUserId;
        var isDriver = shipment.AssignedDriver?.UserId == reporterUserId;
        if (!isShipper && !isDriver)
        {
            return new LifecycleResult(false, "Bạn không có quyền gửi khiếu nại cho chuyến hàng này.");
        }

        if (!DisputableStatuses.Contains(shipment.Status))
        {
            return new LifecycleResult(false, "Trạng thái hiện tại của chuyến hàng không thể chuyển sang khiếu nại.");
        }

        string? evidenceUrl = null;
        if (evidenceImage != null && evidenceImage.Length > 0)
        {
            try
            {
                evidenceUrl = await _fileStorageService.SavePublicImageAsync(evidenceImage, "complaints", cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                return new LifecycleResult(false, ex.Message);
            }
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        var now = DateTime.UtcNow;
        var oldStatus = shipment.Status;

        var againstUserId = isShipper ? shipment.AssignedDriver?.UserId : shipment.Shipper.UserId;

        _dbContext.Complaints.Add(new Complaint
        {
            ShipmentId = shipment.Id,
            ReporterUserId = reporterUserId,
            AgainstUserId = againstUserId,
            Category = category,
            Title = title.Trim(),
            Description = description.Trim(),
            EvidenceImageUrl = evidenceUrl,
            Status = ComplaintStatus.Open,
            CreatedAt = now
        });

        shipment.Status = ShipmentStatus.Disputed;
        shipment.EarlyDeliveryBonus = 0m;
        shipment.EarlyInvoiceDiscount = 0m;
        shipment.UpdatedAt = now;

        _dbContext.ShipmentStatusHistories.Add(new ShipmentStatusHistory
        {
            ShipmentId = shipment.Id,
            ChangedByUserId = reporterUserId,
            OldStatus = oldStatus,
            NewStatus = ShipmentStatus.Disputed,
            Note = $"Phát sinh khiếu nại: {title.Trim()}",
            ProofImageUrl = evidenceUrl,
            ChangedAt = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(againstUserId))
        {
            var targetUrl = isShipper
                ? $"/Driver/Trips/Details/{shipment.Id}"
                : $"/Shipper/Shipments/Details/{shipment.Id}";

            await _notificationService.CreateAndSendAsync(
                againstUserId,
                $"Chuyến {shipment.ShipmentCode} đang có khiếu nại",
                $"Đã phát sinh khiếu nại '{title.Trim()}'. Quản trị viên sẽ kiểm tra lịch sử và xử lý.",
                NotificationType.ComplaintUpdate,
                nameof(Shipment),
                shipment.Id,
                targetUrl,
                cancellationToken);
        }

        return new LifecycleResult(true, "Đã gửi báo cáo sự cố/khiếu nại để Quản trị viên xem xét.");
    }

    private async Task ReleaseFleetIfIdleAsync(Shipment currentShipment, DateTime now, CancellationToken ct)
    {
        var busyStatuses = new[]
        {
            ShipmentStatus.Assigned,
            ShipmentStatus.GoingToPickup,
            ShipmentStatus.PickedUp,
            ShipmentStatus.InTransit
        };

        if (currentShipment.AssignedVehicle != null &&
            currentShipment.AssignedVehicle.OperationalStatus == VehicleOperationalStatus.OnTrip)
        {
            var hasOtherVehicleTrips = await _dbContext.Shipments
                .AnyAsync(s => s.Id != currentShipment.Id &&
                               s.AssignedVehicleId == currentShipment.AssignedVehicle.Id &&
                               busyStatuses.Contains(s.Status), ct);
            if (!hasOtherVehicleTrips)
            {
                currentShipment.AssignedVehicle.OperationalStatus = VehicleOperationalStatus.Ready;
                currentShipment.AssignedVehicle.UpdatedAt = now;
            }
        }

        if (currentShipment.AssignedDriver != null &&
            currentShipment.AssignedDriver.AvailabilityStatus == DriverAvailabilityStatus.OnTrip)
        {
            var hasOtherDriverTrips = await _dbContext.Shipments
                .AnyAsync(s => s.Id != currentShipment.Id &&
                               s.AssignedDriverId == currentShipment.AssignedDriver.Id &&
                               busyStatuses.Contains(s.Status), ct);
            if (!hasOtherDriverTrips)
            {
                currentShipment.AssignedDriver.AvailabilityStatus = DriverAvailabilityStatus.Available;
                currentShipment.AssignedDriver.UpdatedAt = now;
            }
        }
    }
}
