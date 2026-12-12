using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Areas.Admin.ViewModels;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.Services.Interfaces;

namespace TruckLink.Areas.Admin.Controllers;

[Area(AppRoles.Admin)]
[Authorize(Roles = AppRoles.AdminOrDispatcher)]
public class FinanceController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditLogService _auditLogService;
    private readonly INotificationService _notificationService;
    private readonly IDriverWalletService _walletService;

    public FinanceController(
        ApplicationDbContext dbContext,
        IAuditLogService auditLogService,
        INotificationService notificationService,
        IDriverWalletService walletService)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
        _notificationService = notificationService;
        _walletService = walletService;
    }

    private async Task PopulateTabBadgesAsync()
    {
        ViewBag.PendingTollCount = await _dbContext.TripExpenses.AsNoTracking()
            .CountAsync(e => e.Category == ExpenseCategory.Toll && e.ApprovalStatus == ExpenseApprovalStatus.Pending);
        ViewBag.PendingSlaCount = await _dbContext.Shipments.AsNoTracking()
            .CountAsync(s => s.SlaStatus == DeliverySlaStatus.LateUnderReview);
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? year = null, int? month = null)
    {
        var now = DateTime.UtcNow;
        var targetYear = year ?? now.Year;
        var targetMonth = month ?? now.Month;
        var periodStart = new DateTime(targetYear, targetMonth, 1, 0, 0, 0, DateTimeKind.Utc);
        var periodEnd = periodStart.AddMonths(1);

        var shipments = await _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.Shipper).ThenInclude(sh => sh.User)
            .Include(s => s.AssignedDriver!).ThenInclude(d => d.User)
            .Include(s => s.AssignedVehicle)
            .Include(s => s.Expenses)
            .Include(s => s.Invoice)
            .Where(s => s.Status != ShipmentStatus.Cancelled &&
                        s.CreatedAt >= periodStart &&
                        s.CreatedAt < periodEnd)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync();

        var tripRows = shipments.Select(s => new AdminTripFinanceRow
        {
            Shipment = s,
            Revenue = s.Invoice?.Amount ?? Math.Max(0m, (s.FinalPrice ?? s.OfferedPrice) - (s.SlaStatus == DeliverySlaStatus.Early ? s.EarlyInvoiceDiscount : 0m)),
            Expenses = s.Expenses.Where(e => e.ApprovalStatus == ExpenseApprovalStatus.Approved).Sum(e => e.Amount)
        }).ToList();

        var totalRevenue = tripRows.Sum(r => r.Revenue);
        var totalExpenses = tripRows.Sum(r => r.Expenses);
        var maintenanceCost = await _dbContext.VehicleMaintenances
            .AsNoTracking()
            .Where(m => m.StartDate >= periodStart && m.StartDate < periodEnd)
            .SumAsync(m => (decimal?)m.Cost) ?? 0m;

        var unpaidReceivables = await _dbContext.Invoices
            .AsNoTracking()
            .Where(i => i.Status != PaymentStatus.Paid)
            .SumAsync(i => (decimal?)(i.Amount - i.PaidAmount)) ?? 0m;

        await PopulateTabBadgesAsync();

        return View(new AdminFinanceOverviewViewModel
        {
            Year = targetYear,
            Month = targetMonth,
            TotalRevenue = totalRevenue,
            TotalTripExpenses = totalExpenses,
            TotalMaintenanceCost = maintenanceCost,
            NetProfit = totalRevenue - totalExpenses - maintenanceCost,
            UnpaidReceivables = unpaidReceivables,
            TripRows = tripRows
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTripExpense(int shipmentId, ExpenseCategory category, decimal amount, string? note)
    {
        var shipment = await _dbContext.Shipments.FirstOrDefaultAsync(s => s.Id == shipmentId);
        if (shipment == null || amount <= 0)
        {
            TempData["ErrorMessage"] = "Chuyến hàng hoặc số tiền chi phí không hợp lệ.";
            return RedirectToAction(nameof(Index));
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        _dbContext.TripExpenses.Add(new TripExpense
        {
            ShipmentId = shipment.Id,
            Category = category,
            Amount = amount,
            Note = note?.Trim(),
            RecordedByUserId = userId,
            ExpenseDate = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync();
        TempData["SuccessMessage"] = $"Đã ghi nhận chi phí {amount:N0} VNĐ cho chuyến {shipment.ShipmentCode}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Invoices(PaymentStatus? status = null, string? keyword = null)
    {
        var query = _dbContext.Invoices
            .AsNoTracking()
            .Include(i => i.Shipment)
            .Include(i => i.Shipper).ThenInclude(sh => sh.User)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(i => i.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            query = query.Where(i =>
                i.InvoiceNumber.Contains(kw) ||
                i.Shipment.ShipmentCode.Contains(kw) ||
                (i.Shipper.CompanyName != null && i.Shipper.CompanyName.Contains(kw)));
        }

        var invoices = await query
            .OrderBy(i => i.Status == PaymentStatus.Paid)
            .ThenByDescending(i => i.IssuedAt)
            .ToListAsync();

        var totalBilled = await _dbContext.Invoices.AsNoTracking().SumAsync(i => (decimal?)i.Amount) ?? 0m;
        var totalCollected = await _dbContext.Invoices.AsNoTracking().SumAsync(i => (decimal?)i.PaidAmount) ?? 0m;

        await PopulateTabBadgesAsync();

        return View(new AdminInvoicesViewModel
        {
            StatusFilter = status,
            Keyword = keyword,
            TotalBilled = totalBilled,
            TotalCollected = totalCollected,
            Invoices = invoices
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordPayment(int id, decimal paymentAmount, string? note)
    {
        var invoice = await _dbContext.Invoices
            .Include(i => i.Shipment)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (invoice == null)
        {
            return NotFound();
        }

        if (paymentAmount <= 0)
        {
            TempData["ErrorMessage"] = "Số tiền thanh toán phải lớn hơn 0.";
            return RedirectToAction(nameof(Invoices));
        }

        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var oldStatus = invoice.Status.ToString();
        var now = DateTime.UtcNow;

        invoice.PaidAmount = Math.Min(invoice.Amount, invoice.PaidAmount + paymentAmount);
        if (invoice.PaidAmount >= invoice.Amount)
        {
            invoice.Status = PaymentStatus.Paid;
            invoice.PaidAt = now;
        }
        else if (invoice.PaidAmount > 0)
        {
            invoice.Status = PaymentStatus.PartiallyPaid;
        }

        if (!string.IsNullOrWhiteSpace(note))
        {
            invoice.Note = note.Trim();
        }

        invoice.Shipment.PaymentStatus = invoice.Status;
        invoice.Shipment.UpdatedAt = now;

        await _dbContext.SaveChangesAsync();

        await _auditLogService.LogAsync(
            adminUserId, "RecordInvoicePayment", nameof(Invoice), invoice.Id.ToString(),
            oldStatus, invoice.Status.ToString(),
            $"Thu {paymentAmount:N0} VNĐ cho hóa đơn {invoice.InvoiceNumber}",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["SuccessMessage"] = $"Đã cập nhật thanh toán cho hóa đơn {invoice.InvoiceNumber} ({invoice.PaidAmount:N0}/{invoice.Amount:N0} VNĐ).";
        return RedirectToAction(nameof(Invoices));
    }

    [HttpGet]
    public async Task<IActionResult> Settlements(int? year = null, int? month = null)
    {
        var now = DateTime.UtcNow;
        var targetYear = year ?? now.Year;
        var targetMonth = month ?? now.Month;

        var settlements = await _dbContext.DriverSettlements
            .AsNoTracking()
            .Include(s => s.Driver).ThenInclude(d => d.User)
            .Where(s => s.Year == targetYear && s.Month == targetMonth)
            .OrderBy(s => s.Driver.EmployeeCode ?? "ZZZ")
            .ToListAsync();

        await PopulateTabBadgesAsync();

        return View(new AdminSettlementsViewModel
        {
            Year = targetYear,
            Month = targetMonth,
            TotalPayrollAmount = settlements.Sum(s => s.TotalPayable),
            PaidCount = settlements.Count(s => s.Status == SettlementStatus.Paid),
            Settlements = settlements
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateMonthly(int year, int month)
    {
        if (month < 1 || month > 12 || year < 2020 || year > 2100)
        {
            TempData["ErrorMessage"] = "Kỳ lương không hợp lệ.";
            return RedirectToAction(nameof(Settlements));
        }

        var periodStart = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
        var periodEnd = periodStart.AddMonths(1);

        var drivers = await _dbContext.Drivers
            .Include(d => d.User)
            .Where(d => d.VerificationStatus == AccountVerificationStatus.Verified)
            .ToListAsync();

        var completedShipments = await _dbContext.Shipments
            .AsNoTracking()
            .Where(s => s.AssignedDriverId.HasValue &&
                        s.Status == ShipmentStatus.Completed &&
                        s.CompletedAt.HasValue &&
                        s.CompletedAt.Value >= periodStart &&
                        s.CompletedAt.Value < periodEnd)
            .Select(s => new
            {
                DriverId = s.AssignedDriverId!.Value,
                Distance = s.EstimatedDistanceKm ?? 0m,
                EarlyBonus = s.SlaStatus == DeliverySlaStatus.Early ? s.EarlyDeliveryBonus : 0m,
                LatePenalty = s.SlaStatus == DeliverySlaStatus.LatePenalized && !s.PenaltyWaived ? s.LateDeliveryPenalty : 0m
            })
            .ToListAsync();

        var existingMap = await _dbContext.DriverSettlements
            .Where(s => s.Year == year && s.Month == month)
            .ToDictionaryAsync(s => s.DriverId);

        foreach (var d in drivers)
        {
            var driverTrips = completedShipments.Where(x => x.DriverId == d.Id).ToList();
            var tripsCount = driverTrips.Count;
            var totalKm = driverTrips.Sum(x => x.Distance);
            var allowance = tripsCount * d.TripAllowanceRate;
            var bonus = driverTrips.Sum(x => x.EarlyBonus);
            var deduction = driverTrips.Sum(x => x.LatePenalty);
            var totalPayable = Math.Max(0m, d.BaseSalary + allowance + bonus - deduction);

            if (existingMap.TryGetValue(d.Id, out var existing))
            {
                if (existing.Status != SettlementStatus.Paid)
                {
                    existing.CompletedTrips = tripsCount;
                    existing.TotalDistanceKm = totalKm;
                    existing.BaseSalary = d.BaseSalary;
                    existing.TripAllowanceTotal = allowance;
                    existing.Bonus = bonus;
                    existing.Deduction = deduction;
                    existing.TotalPayable = totalPayable;
                }
            }
            else
            {
                _dbContext.DriverSettlements.Add(new DriverSettlement
                {
                    DriverId = d.Id,
                    Year = year,
                    Month = month,
                    CompletedTrips = tripsCount,
                    TotalDistanceKm = totalKm,
                    BaseSalary = d.BaseSalary,
                    TripAllowanceTotal = allowance,
                    Bonus = bonus,
                    Deduction = deduction,
                    TotalPayable = totalPayable,
                    Status = SettlementStatus.Draft,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        await _dbContext.SaveChangesAsync();

        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await _auditLogService.LogAsync(
            adminUserId, "GenerateDriverSettlements", nameof(DriverSettlement), $"{year}-{month:D2}",
            null, $"{drivers.Count} drivers", $"Tính bảng lương kỳ {month:D2}/{year}",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["SuccessMessage"] = $"Đã tổng hợp bảng lương kỳ {month:D2}/{year} cho {drivers.Count} tài xế công ty.";
        return RedirectToAction(nameof(Settlements), new { year, month });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkSettlementPaid(int id)
    {
        var settlement = await _dbContext.DriverSettlements
            .Include(s => s.Driver)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (settlement == null)
        {
            return NotFound();
        }

        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var now = DateTime.UtcNow;
        settlement.Status = SettlementStatus.Paid;
        settlement.PaidAt = now;
        await _dbContext.SaveChangesAsync();

        await _auditLogService.LogAsync(
            adminUserId, "PayDriverSettlement", nameof(DriverSettlement), settlement.Id.ToString(),
            null, SettlementStatus.Paid.ToString(), $"Chi trả lương T{settlement.Month}/{settlement.Year} cho {settlement.Driver.EmployeeCode}",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        await _notificationService.CreateAndSendAsync(
            settlement.Driver.UserId,
            $"Đã thanh toán lương T{settlement.Month:D2}/{settlement.Year}",
            $"Tổng thu nhập {settlement.TotalPayable:N0} VNĐ đã được ghi nhận thanh toán.",
            NotificationType.System,
            nameof(DriverSettlement),
            settlement.Id,
            "/Driver/Dashboard");

        TempData["SuccessMessage"] = $"Đã xác nhận chi trả lương kỳ {settlement.Month:D2}/{settlement.Year}.";
        return RedirectToAction(nameof(Settlements), new { year = settlement.Year, month = settlement.Month });
    }

    [HttpGet]
    public async Task<IActionResult> Pricing()
    {
        var rules = await _dbContext.PricingRules
            .AsNoTracking()
            .Include(r => r.VehicleType)
            .Include(r => r.BodyType)
            .OrderBy(r => r.VehicleTypeId)
            .ThenBy(r => r.MinPayloadTons)
            .ToListAsync();

        await PopulateTabBadgesAsync();

        return View(new AdminPricingViewModel { Rules = rules });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePricingRule(
        int id,
        decimal baseFare,
        decimal pricePerKm,
        decimal coldChainSurchargePercent,
        decimal earlyBonusPercentPerHour,
        decimal earlyBonusMaxPercent,
        int lateReviewThresholdHours,
        decimal latePenaltyPerHour,
        bool isActive)
    {
        var rule = await _dbContext.PricingRules.FirstOrDefaultAsync(r => r.Id == id);
        if (rule == null)
        {
            return NotFound();
        }

        rule.BaseFare = Math.Max(0m, baseFare);
        rule.PricePerKm = Math.Max(0m, pricePerKm);
        rule.ColdChainSurchargePercent = Math.Clamp(coldChainSurchargePercent, 0m, 100m);
        rule.EarlyBonusPercentPerHour = Math.Clamp(earlyBonusPercentPerHour, 0m, 20m);
        rule.EarlyBonusMaxPercent = Math.Clamp(earlyBonusMaxPercent, 0m, 50m);
        rule.LateReviewThresholdHours = Math.Clamp(lateReviewThresholdHours, 0, 48);
        rule.LatePenaltyPerHour = Math.Max(0m, latePenaltyPerHour);
        rule.IsActive = isActive;
        rule.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();

        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await _auditLogService.LogAsync(
            adminUserId, "UpdatePricingRule", nameof(PricingRule), rule.Id.ToString(),
            null, $"{rule.BaseFare:N0} + {rule.PricePerKm:N0}/km | Early {rule.EarlyBonusPercentPerHour:0.#}%/h (max {rule.EarlyBonusMaxPercent:0.#}%) | Late >{rule.LateReviewThresholdHours}h: {rule.LatePenaltyPerHour:N0}/h",
            $"Cập nhật bảng giá & chính sách SLA {rule.Name}",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["SuccessMessage"] = $"Đã cập nhật bảng giá '{rule.Name}'.";
        return RedirectToAction(nameof(Pricing));
    }

    [HttpGet]
    public async Task<IActionResult> TollApprovals(ExpenseApprovalStatus? status = null)
    {
        var allTolls = await _dbContext.TripExpenses
            .AsNoTracking()
            .Include(e => e.Shipment).ThenInclude(s => s.AssignedDriver!).ThenInclude(d => d.User)
            .Include(e => e.Shipment).ThenInclude(s => s.AssignedVehicle)
            .Include(e => e.RecordedByUser)
            .Include(e => e.ApprovedByUser)
            .Where(e => e.Category == ExpenseCategory.Toll)
            .OrderBy(e => e.ApprovalStatus != ExpenseApprovalStatus.Pending)
            .ThenByDescending(e => e.CreatedAt)
            .ToListAsync();

        var filtered = status.HasValue
            ? allTolls.Where(e => e.ApprovalStatus == status.Value).ToList()
            : allTolls;

        var driversWithBalance = await _dbContext.Drivers
            .AsNoTracking()
            .Include(d => d.User)
            .Where(d => d.WalletBalance > 0)
            .OrderByDescending(d => d.WalletBalance)
            .ToListAsync();

        var recentTx = await _dbContext.DriverWalletTransactions
            .AsNoTracking()
            .Include(t => t.Driver).ThenInclude(d => d.User)
            .Include(t => t.Shipment)
            .OrderByDescending(t => t.CreatedAt)
            .Take(25)
            .ToListAsync();

        await PopulateTabBadgesAsync();

        return View(new AdminTollApprovalsViewModel
        {
            StatusFilter = status,
            PendingCount = allTolls.Count(e => e.ApprovalStatus == ExpenseApprovalStatus.Pending),
            PendingAmount = allTolls.Where(e => e.ApprovalStatus == ExpenseApprovalStatus.Pending).Sum(e => e.Amount),
            ApprovedTotalAmount = allTolls.Where(e => e.ApprovalStatus == ExpenseApprovalStatus.Approved).Sum(e => e.Amount),
            TotalWalletLiability = driversWithBalance.Sum(d => d.WalletBalance),
            TollExpenses = filtered,
            DriversWithBalance = driversWithBalance,
            RecentWalletTransactions = recentTx
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveToll(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _walletService.ApproveTollExpenseAsync(id, userId, HttpContext.Connection.RemoteIpAddress?.ToString());
        TempData[res.Succeeded ? "SuccessMessage" : "ErrorMessage"] = res.Message;
        return RedirectToAction(nameof(TollApprovals));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectToll(int id, string rejectionReason)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _walletService.RejectTollExpenseAsync(id, userId, rejectionReason, HttpContext.Connection.RemoteIpAddress?.ToString());
        TempData[res.Succeeded ? "SuccessMessage" : "ErrorMessage"] = res.Message;
        return RedirectToAction(nameof(TollApprovals));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PayoutWallet(int driverId, decimal amount, string? note)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _walletService.PayoutDriverWalletAsync(driverId, amount, userId, note, HttpContext.Connection.RemoteIpAddress?.ToString());
        TempData[res.Succeeded ? "SuccessMessage" : "ErrorMessage"] = res.Message;
        return RedirectToAction(nameof(TollApprovals));
    }

    [HttpGet]
    public async Task<IActionResult> SlaReviews(DeliverySlaStatus? status = null)
    {
        var allSlaShipments = await _dbContext.Shipments
            .AsNoTracking()
            .Include(s => s.Shipper).ThenInclude(sh => sh.User)
            .Include(s => s.AssignedDriver!).ThenInclude(d => d.User)
            .Include(s => s.AssignedVehicle)
            .Include(s => s.PenaltyReviewedByUser)
            .Where(s => s.SlaStatus != DeliverySlaStatus.None && s.SlaStatus != DeliverySlaStatus.OnTime)
            .OrderBy(s => s.SlaStatus != DeliverySlaStatus.LateUnderReview)
            .ThenByDescending(s => s.DeliveredAt ?? s.UpdatedAt ?? s.CreatedAt)
            .ToListAsync();

        var filtered = status.HasValue
            ? allSlaShipments.Where(s => s.SlaStatus == status.Value).ToList()
            : allSlaShipments;

        await PopulateTabBadgesAsync();

        return View(new AdminSlaReviewsViewModel
        {
            StatusFilter = status,
            PendingReviewCount = allSlaShipments.Count(s => s.SlaStatus == DeliverySlaStatus.LateUnderReview),
            PenalizedCount = allSlaShipments.Count(s => s.SlaStatus == DeliverySlaStatus.LatePenalized),
            WaivedCount = allSlaShipments.Count(s => s.SlaStatus == DeliverySlaStatus.LateWaived),
            EarlyCount = allSlaShipments.Count(s => s.SlaStatus == DeliverySlaStatus.Early),
            TotalEarlyBonuses = allSlaShipments.Where(s => s.SlaStatus == DeliverySlaStatus.Early).Sum(s => s.EarlyDeliveryBonus),
            TotalPenalties = allSlaShipments.Where(s => s.SlaStatus == DeliverySlaStatus.LatePenalized && !s.PenaltyWaived).Sum(s => s.LateDeliveryPenalty),
            Shipments = filtered
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WaivePenalty(int shipmentId, PenaltyWaiveReasonCategory category, string reason)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _walletService.WaiveLatePenaltyAsync(shipmentId, category, reason, userId, HttpContext.Connection.RemoteIpAddress?.ToString());
        TempData[res.Succeeded ? "SuccessMessage" : "ErrorMessage"] = res.Message;
        return RedirectToAction(nameof(SlaReviews));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmPenalty(int shipmentId, decimal penaltyAmount, string? note)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _walletService.ConfirmLatePenaltyAsync(shipmentId, penaltyAmount, userId, note, HttpContext.Connection.RemoteIpAddress?.ToString());
        TempData[res.Succeeded ? "SuccessMessage" : "ErrorMessage"] = res.Message;
        return RedirectToAction(nameof(SlaReviews));
    }
}
