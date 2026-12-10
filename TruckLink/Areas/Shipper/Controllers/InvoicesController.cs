using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckLink.Constants;
using TruckLink.Data;

namespace TruckLink.Areas.Shipper.Controllers;

[Area(AppRoles.Shipper)]
[Authorize(Roles = AppRoles.Shipper)]
public class InvoicesController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public InvoicesController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var shipper = await _dbContext.Shippers
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId);

        if (shipper == null)
        {
            return NotFound();
        }

        var invoices = await _dbContext.Invoices
            .AsNoTracking()
            .Include(i => i.Shipment)
            .Where(i => i.ShipperId == shipper.Id)
            .OrderByDescending(i => i.IssuedAt)
            .ToListAsync();

        return View(invoices);
    }
}
