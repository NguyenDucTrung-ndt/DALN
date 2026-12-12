using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Areas.Driver.ViewModels;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Enums;

namespace TruckLink.Areas.Driver.Controllers;

[Area(AppRoles.Driver)]
[Authorize(Roles = AppRoles.Driver)]
public class WalletController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public WalletController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var driver = await _dbContext.Drivers
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.UserId == userId);

        if (driver == null)
        {
            return NotFound();
        }

        var transactions = await _dbContext.DriverWalletTransactions
            .AsNoTracking()
            .Include(t => t.Shipment)
            .Where(t => t.DriverId == driver.Id)
            .OrderByDescending(t => t.CreatedAt)
            .Take(60)
            .ToListAsync();

        var tollExpenses = await _dbContext.TripExpenses
            .AsNoTracking()
            .Include(e => e.Shipment)
            .Where(e => e.Category == ExpenseCategory.Toll &&
                        (e.RecordedByUserId == userId || e.Shipment.AssignedDriverId == driver.Id))
            .OrderByDescending(e => e.CreatedAt)
            .Take(40)
            .ToListAsync();

        var totalApproved = transactions
            .Where(t => t.Type == WalletTransactionType.TollReimbursement)
            .Sum(t => t.Amount);

        var totalPaidOut = transactions
            .Where(t => t.Type == WalletTransactionType.Payout)
            .Sum(t => Math.Abs(t.Amount));

        return View(new DriverWalletViewModel
        {
            WalletBalance = driver.WalletBalance,
            TotalTollApproved = totalApproved,
            TotalPaidOut = totalPaidOut,
            PendingTollCount = tollExpenses.Count(e => e.ApprovalStatus == ExpenseApprovalStatus.Pending),
            Transactions = transactions,
            TollExpenses = tollExpenses
        });
    }
}
