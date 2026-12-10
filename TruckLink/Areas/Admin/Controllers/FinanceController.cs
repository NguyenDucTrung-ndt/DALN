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

    public FinanceController(
        ApplicationDbContext dbContext,
        IAuditLogService auditLogService,
        INotificationService notificationService)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
        _notificationService = notificationService;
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
            .Where(s => s.Status != ShipmentStatus.Cancelled &&
                        s.CreatedAt >= periodStart &&
                        s.CreatedAt < periodEnd)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync();

        var tripRows = shipments.Select(s => new AdminTripFinanceRow
        {
            Shipment = s,
            Revenue = s.FinalPrice ?? s.OfferedPrice,
            Expenses = s.Expenses.Sum(e => e.Amount)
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
            .Select(s => new { DriverId = s.AssignedDriverId!.Value, Distance = s.EstimatedDistanceKm ?? 0m })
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

            if (existingMap.TryGetValue(d.Id, out var existing))
            {
                if (existing.Status != SettlementStatus.Paid)
                {
                    existing.CompletedTrips = tripsCount;
                    existing.TotalDistanceKm = totalKm;
                    existing.BaseSalary = d.BaseSalary;
                    existing.TripAllowanceTotal = allowance;
                    existing.TotalPayable = d.BaseSalary + allowance + existing.Bonus - existing.Deduction;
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
                    Bonus = 0m,
                    Deduction = 0m,
                    TotalPayable = d.BaseSalary + allowance,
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

        return View(new AdminPricingViewModel { Rules = rules });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePricingRule(
        int id,
        decimal baseFare,
        decimal pricePerKm,
        decimal coldChainSurchargePercent,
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
        rule.IsActive = isActive;
        rule.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();

        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await _auditLogService.LogAsync(
            adminUserId, "UpdatePricingRule", nameof(PricingRule), rule.Id.ToString(),
            null, $"{rule.BaseFare:N0} + {rule.PricePerKm:N0}/km", $"Cập nhật bảng giá {rule.Name}",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["SuccessMessage"] = $"Đã cập nhật bảng giá '{rule.Name}'.";
        return RedirectToAction(nameof(Pricing));
    }
}
