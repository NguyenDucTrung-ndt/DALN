using Microsoft.EntityFrameworkCore;
using TruckLink.Data;
using TruckLink.Helpers;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Services.Implementations;

/// <summary>
/// Quản lý nghiệp vụ duyệt phụ phí cầu đường vào Ví tài xế, chi trả ví và xem xét/miễn trừ phạt SLA.
/// </summary>
public class DriverWalletService : IDriverWalletService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditLogService _auditLogService;
    private readonly INotificationService _notificationService;

    public DriverWalletService(
        ApplicationDbContext dbContext,
        IAuditLogService auditLogService,
        INotificationService notificationService)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
        _notificationService = notificationService;
    }

    public async Task<WalletActionResult> ApproveTollExpenseAsync(
        int expenseId,
        string reviewerUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var expense = await _dbContext.TripExpenses
            .Include(e => e.Shipment)
                .ThenInclude(s => s.AssignedDriver)
            .FirstOrDefaultAsync(e => e.Id == expenseId, cancellationToken);

        if (expense == null)
        {
            return new WalletActionResult(false, "Không tìm thấy chứng từ chi phí.");
        }

        if (expense.Category != ExpenseCategory.Toll)
        {
            return new WalletActionResult(false, "Chỉ chứng từ Cầu đường / BOT mới áp dụng quy trình duyệt hoàn ứng vào ví.");
        }

        if (expense.ApprovalStatus != ExpenseApprovalStatus.Pending || expense.WalletCredited)
        {
            return new WalletActionResult(false, "Hóa đơn cầu đường này đã được xử lý trước đó.");
        }

        var driver = expense.Shipment.AssignedDriver
                     ?? await _dbContext.Drivers.FirstOrDefaultAsync(d => d.UserId == expense.RecordedByUserId, cancellationToken);
        if (driver == null)
        {
            return new WalletActionResult(false, "Không xác định được tài xế nhận hoàn ứng.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var alreadyCredited = await _dbContext.DriverWalletTransactions
                .AnyAsync(t => t.TripExpenseId == expense.Id, cancellationToken);
            if (alreadyCredited)
            {
                return new WalletActionResult(false, "Khoản cầu đường này đã được cộng vào ví trước đó.");
            }

            var now = DateTime.UtcNow;
            var balanceBefore = driver.WalletBalance;
            var balanceAfter = balanceBefore + expense.Amount;

            driver.WalletBalance = balanceAfter;
            driver.UpdatedAt = now;

            expense.ApprovalStatus = ExpenseApprovalStatus.Approved;
            expense.WalletCredited = true;
            expense.ApprovedByUserId = reviewerUserId;
            expense.ApprovedAt = now;
            expense.RejectionReason = null;

            var desc = $"Hoàn ứng cầu đường chuyến {expense.Shipment.ShipmentCode}" +
                       (string.IsNullOrWhiteSpace(expense.Note) ? string.Empty : $": {expense.Note}");

            _dbContext.DriverWalletTransactions.Add(new DriverWalletTransaction
            {
                DriverId = driver.Id,
                ShipmentId = expense.ShipmentId,
                TripExpenseId = expense.Id,
                Type = WalletTransactionType.TollReimbursement,
                Amount = expense.Amount,
                BalanceBefore = balanceBefore,
                BalanceAfter = balanceAfter,
                Description = desc.Length > 500 ? desc[..500] : desc,
                CreatedByUserId = reviewerUserId,
                CreatedAt = now
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new WalletActionResult(false, "Dữ liệu vừa được xử lý đồng thời bởi người khác. Vui lòng tải lại trang.");
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new WalletActionResult(false, "Không thể cộng ví vì chứng từ đã được hạch toán trước đó.");
        }

        await _auditLogService.LogAsync(
            reviewerUserId,
            "ApproveTollExpense",
            nameof(TripExpense),
            expense.Id.ToString(),
            ExpenseApprovalStatus.Pending.ToString(),
            ExpenseApprovalStatus.Approved.ToString(),
            $"Duyệt phụ phí cầu đường {expense.Amount:N0} VNĐ vào ví tài xế {driver.EmployeeCode ?? driver.Id.ToString()} (Chuyến {expense.Shipment.ShipmentCode})",
            ipAddress,
            cancellationToken);

        await _notificationService.CreateAndSendAsync(
            driver.UserId,
            $"Đã duyệt phụ phí cầu đường +{expense.Amount:N0} VNĐ",
            $"Hóa đơn cầu đường chuyến {expense.Shipment.ShipmentCode} đã được duyệt và cộng vào Ví tài xế. Số dư hiện tại: {driver.WalletBalance:N0} VNĐ.",
            NotificationType.System,
            nameof(Driver),
            driver.Id,
            "/Driver/Wallet",
            cancellationToken);

        return new WalletActionResult(true, $"Đã duyệt {expense.Amount:N0} VNĐ và cộng vào ví tài xế ({driver.EmployeeCode ?? $"#{driver.Id}"}).");
    }

    public async Task<WalletActionResult> RejectTollExpenseAsync(
        int expenseId,
        string reviewerUserId,
        string rejectionReason,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rejectionReason))
        {
            return new WalletActionResult(false, "Vui lòng nhập lý do từ chối hóa đơn cầu đường.");
        }

        var expense = await _dbContext.TripExpenses
            .Include(e => e.Shipment)
                .ThenInclude(s => s.AssignedDriver)
            .FirstOrDefaultAsync(e => e.Id == expenseId, cancellationToken);

        if (expense == null)
        {
            return new WalletActionResult(false, "Không tìm thấy chứng từ chi phí.");
        }

        if (expense.Category != ExpenseCategory.Toll || expense.ApprovalStatus != ExpenseApprovalStatus.Pending || expense.WalletCredited)
        {
            return new WalletActionResult(false, "Chứng từ này không ở trạng thái chờ duyệt.");
        }

        var now = DateTime.UtcNow;
        var reason = rejectionReason.Trim();
        expense.ApprovalStatus = ExpenseApprovalStatus.Rejected;
        expense.ApprovedByUserId = reviewerUserId;
        expense.ApprovedAt = now;
        expense.RejectionReason = reason;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var driverUserId = expense.Shipment.AssignedDriver?.UserId ?? expense.RecordedByUserId;
        await _auditLogService.LogAsync(
            reviewerUserId,
            "RejectTollExpense",
            nameof(TripExpense),
            expense.Id.ToString(),
            ExpenseApprovalStatus.Pending.ToString(),
            ExpenseApprovalStatus.Rejected.ToString(),
            $"Từ chối cầu đường {expense.Amount:N0} VNĐ chuyến {expense.Shipment.ShipmentCode}: {reason}",
            ipAddress,
            cancellationToken);

        await _notificationService.CreateAndSendAsync(
            driverUserId,
            $"Từ chối hóa đơn cầu đường {expense.Shipment.ShipmentCode}",
            $"Lý do: {reason}. Vui lòng kiểm tra và nộp lại ảnh hóa đơn hợp lệ nếu có phát sinh thực tế.",
            NotificationType.System,
            nameof(Shipment),
            expense.ShipmentId,
            $"/Driver/Trips/Index?selectedId={expense.ShipmentId}",
            cancellationToken);

        return new WalletActionResult(true, $"Đã từ chối chứng từ cầu đường chuyến {expense.Shipment.ShipmentCode}.");
    }

    public async Task<WalletActionResult> PayoutDriverWalletAsync(
        int driverId,
        decimal amount,
        string adminUserId,
        string? note,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (amount <= 0)
        {
            return new WalletActionResult(false, "Số tiền chi trả ví phải lớn hơn 0.");
        }

        var driver = await _dbContext.Drivers
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == driverId, cancellationToken);

        if (driver == null)
        {
            return new WalletActionResult(false, "Không tìm thấy tài xế.");
        }

        if (amount > driver.WalletBalance)
        {
            return new WalletActionResult(false, $"Số tiền chi trả ({amount:N0} VNĐ) vượt quá số dư ví hiện tại ({driver.WalletBalance:N0} VNĐ).");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var now = DateTime.UtcNow;
            var balanceBefore = driver.WalletBalance;
            var balanceAfter = balanceBefore - amount;

            driver.WalletBalance = balanceAfter;
            driver.UpdatedAt = now;

            var desc = string.IsNullOrWhiteSpace(note)
                ? "Chi trả / tất toán tiền hoàn ứng cầu đường cho tài xế"
                : $"Chi trả ví: {note.Trim()}";

            _dbContext.DriverWalletTransactions.Add(new DriverWalletTransaction
            {
                DriverId = driver.Id,
                Type = WalletTransactionType.Payout,
                Amount = -amount,
                BalanceBefore = balanceBefore,
                BalanceAfter = balanceAfter,
                Description = desc.Length > 500 ? desc[..500] : desc,
                CreatedByUserId = adminUserId,
                CreatedAt = now
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new WalletActionResult(false, "Số dư ví vừa thay đổi bởi giao dịch khác. Vui lòng thử lại.");
        }

        await _auditLogService.LogAsync(
            adminUserId,
            "PayoutDriverWallet",
            nameof(Driver),
            driver.Id.ToString(),
            null,
            $"-{amount:N0} VNĐ (còn {driver.WalletBalance:N0} VNĐ)",
            string.IsNullOrWhiteSpace(note) ? $"Chi trả ví cho tài xế {driver.EmployeeCode ?? driver.User.FullName}" : note.Trim(),
            ipAddress,
            cancellationToken);

        await _notificationService.CreateAndSendAsync(
            driver.UserId,
            $"Đã chi trả ví tài xế {amount:N0} VNĐ",
            $"Công ty đã thanh toán {amount:N0} VNĐ tiền hoàn ứng cầu đường. Số dư ví còn lại: {driver.WalletBalance:N0} VNĐ.",
            NotificationType.System,
            nameof(Driver),
            driver.Id,
            "/Driver/Wallet",
            cancellationToken);

        return new WalletActionResult(true, $"Đã chi trả {amount:N0} VNĐ từ ví của {driver.User.FullName}.");
    }

    public async Task<WalletActionResult> WaiveLatePenaltyAsync(
        int shipmentId,
        PenaltyWaiveReasonCategory category,
        string reason,
        string reviewerUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return new WalletActionResult(false, "Vui lòng nhập chi tiết lý do miễn trừ phạt.");
        }

        var shipment = await _dbContext.Shipments
            .Include(s => s.AssignedDriver)
            .FirstOrDefaultAsync(s => s.Id == shipmentId, cancellationToken);

        if (shipment == null)
        {
            return new WalletActionResult(false, "Không tìm thấy chuyến hàng.");
        }

        if (shipment.SlaStatus is not (DeliverySlaStatus.LateUnderReview or DeliverySlaStatus.LatePenalized))
        {
            return new WalletActionResult(false, "Chuyến hàng này không nằm trong diện xem xét hoặc đang bị phạt giao trễ.");
        }

        var now = DateTime.UtcNow;
        var oldState = $"{shipment.SlaStatus} ({shipment.LateDeliveryPenalty:N0} VNĐ)";
        var catLabel = DeliverySlaHelper.GetWaiveCategoryLabel(category);
        var trimmedReason = reason.Trim();

        shipment.PenaltyWaived = true;
        shipment.PenaltyWaiveCategory = category;
        shipment.PenaltyWaiveReason = trimmedReason;
        shipment.SlaStatus = DeliverySlaStatus.LateWaived;
        shipment.LateDeliveryPenalty = 0m;
        shipment.PenaltyReviewedByUserId = reviewerUserId;
        shipment.PenaltyReviewedAt = now;
        shipment.UpdatedAt = now;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(
            reviewerUserId,
            "WaiveLatePenalty",
            nameof(Shipment),
            shipment.Id.ToString(),
            oldState,
            $"{DeliverySlaStatus.LateWaived} (0 VNĐ)",
            $"Miễn phạt giao trễ chuyến {shipment.ShipmentCode} [{catLabel}]: {trimmedReason}",
            ipAddress,
            cancellationToken);

        if (shipment.AssignedDriver != null)
        {
            await _notificationService.CreateAndSendAsync(
                shipment.AssignedDriver.UserId,
                $"Đã miễn trừ phạt chuyến {shipment.ShipmentCode}",
                $"Lý do: [{catLabel}] {trimmedReason}. Chuyến này không bị khấu trừ vào bảng lương.",
                NotificationType.System,
                nameof(Shipment),
                shipment.Id,
                $"/Driver/Trips/Index?selectedId={shipment.Id}",
                cancellationToken);
        }

        return new WalletActionResult(true, $"Đã miễn trừ phạt giao quá hạn cho chuyến {shipment.ShipmentCode} (Lý do: {catLabel}).");
    }

    public async Task<WalletActionResult> ConfirmLatePenaltyAsync(
        int shipmentId,
        decimal penaltyAmount,
        string reviewerUserId,
        string? note,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (penaltyAmount <= 0)
        {
            return new WalletActionResult(false, "Số tiền phạt áp dụng phải lớn hơn 0.");
        }

        var shipment = await _dbContext.Shipments
            .Include(s => s.AssignedDriver)
            .FirstOrDefaultAsync(s => s.Id == shipmentId, cancellationToken);

        if (shipment == null)
        {
            return new WalletActionResult(false, "Không tìm thấy chuyến hàng.");
        }

        if (shipment.SlaStatus is not (DeliverySlaStatus.LateUnderReview or DeliverySlaStatus.LatePenalized))
        {
            return new WalletActionResult(false, "Chỉ áp dụng cho chuyến quá hạn đang chờ xem xét hoặc đang áp phạt.");
        }

        var now = DateTime.UtcNow;
        var oldState = $"{shipment.SlaStatus} ({shipment.LateDeliveryPenalty:N0} VNĐ)";

        shipment.PenaltyWaived = false;
        shipment.PenaltyWaiveCategory = null;
        shipment.PenaltyWaiveReason = string.IsNullOrWhiteSpace(note) ? "Xác nhận phạt giao hàng quá hạn sau xem xét." : note.Trim();
        shipment.SlaStatus = DeliverySlaStatus.LatePenalized;
        shipment.LateDeliveryPenalty = penaltyAmount;
        shipment.PenaltyReviewedByUserId = reviewerUserId;
        shipment.PenaltyReviewedAt = now;
        shipment.UpdatedAt = now;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(
            reviewerUserId,
            "ConfirmLatePenalty",
            nameof(Shipment),
            shipment.Id.ToString(),
            oldState,
            $"{DeliverySlaStatus.LatePenalized} ({penaltyAmount:N0} VNĐ)",
            $"Áp phạt giao trễ chuyến {shipment.ShipmentCode}: {penaltyAmount:N0} VNĐ ({shipment.PenaltyWaiveReason})",
            ipAddress,
            cancellationToken);

        if (shipment.AssignedDriver != null)
        {
            await _notificationService.CreateAndSendAsync(
                shipment.AssignedDriver.UserId,
                $"Thông báo khấu trừ SLA chuyến {shipment.ShipmentCode}",
                $"Sau xem xét, chuyến giao trễ bị khấu trừ {penaltyAmount:N0} VNĐ vào bảng lương tháng. Ghi chú: {shipment.PenaltyWaiveReason}",
                NotificationType.System,
                nameof(Shipment),
                shipment.Id,
                $"/Driver/Trips/Index?selectedId={shipment.Id}",
                cancellationToken);
        }

        return new WalletActionResult(true, $"Đã xác nhận áp phạt {penaltyAmount:N0} VNĐ cho chuyến {shipment.ShipmentCode}.");
    }
}
