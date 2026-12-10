using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TruckLink.Constants;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;
using TruckLink.ViewModels;

namespace TruckLink.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _dbContext;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext dbContext,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _dbContext = dbContext;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return await RedirectToDashboardByCurrentUserAsync();
        }

        return View(new LoginUiViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginUiViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim();
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không chính xác.");
            return View(model);
        }

        if (!user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Tài khoản của bạn hiện đang bị khóa. Vui lòng liên hệ Quản trị viên.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            return await RedirectToDashboardByUserAsync(user);
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Tài khoản tạm thời bị khóa do đăng nhập sai nhiều lần. Vui lòng thử lại sau 15 phút.");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không chính xác.");
        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Register(string? role)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return await RedirectToDashboardByCurrentUserAsync();
        }

        return View(new RegisterUiViewModel
        {
            SelectedRole = AppRoles.Shipper
        });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterUiViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Bảo vệ tuyệt đối mô hình Công ty vận tải (Model A): chỉ cho phép Khách hàng (Shipper) tự đăng ký.
        if (model.SelectedRole != AppRoles.Shipper)
        {
            ModelState.AddModelError(nameof(model.SelectedRole),
                "Cổng đăng ký công khai chỉ dành cho Khách hàng (Chủ hàng). Tài xế nhân viên công ty được cấp tài khoản bởi Quản trị viên/Điều phối.");
            return View(model);
        }

        var email = model.Email.Trim();
        var existingUser = await _userManager.FindByEmailAsync(email);
        if (existingUser != null)
        {
            ModelState.AddModelError(nameof(model.Email), $"Email '{email}' đã được sử dụng cho một tài khoản khác.");
            return View(model);
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        try
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                PhoneNumber = model.PhoneNumber.Trim(),
                FullName = model.FullName.Trim(),
                Address = model.Address?.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(user, model.Password);
            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                await transaction.RollbackAsync();
                return View(model);
            }

            var roleResult = await _userManager.AddToRoleAsync(user, model.SelectedRole);
            if (!roleResult.Succeeded)
            {
                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                await transaction.RollbackAsync();
                return View(model);
            }

            if (model.SelectedRole == AppRoles.Driver)
            {
                _dbContext.Drivers.Add(new Driver
                {
                    UserId = user.Id,
                    VerificationStatus = AccountVerificationStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                });
            }
            else
            {
                _dbContext.Shippers.Add(new Shipper
                {
                    UserId = user.Id,
                    CompanyName = model.FullName.Trim(),
                    ShipperType = ShipperType.Individual,
                    BusinessAddress = model.Address!.Trim(),
                    ContactPhone = model.PhoneNumber.Trim(),
                    VerificationStatus = AccountVerificationStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            await _signInManager.SignInAsync(user, isPersistent: false);
            return await RedirectToDashboardByUserAsync(user);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Lỗi không mong muốn khi đăng ký tài khoản mới.");
            ModelState.AddModelError(string.Empty, "Không thể hoàn tất đăng ký lúc này. Vui lòng thử lại sau.");
            return View(model);
        }
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home", new { area = "" });
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private async Task<IActionResult> RedirectToDashboardByCurrentUserAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }
        return await RedirectToDashboardByUserAsync(user);
    }

    private async Task<IActionResult> RedirectToDashboardByUserAsync(ApplicationUser user)
    {
        if (await _userManager.IsInRoleAsync(user, AppRoles.Admin) ||
            await _userManager.IsInRoleAsync(user, AppRoles.Dispatcher))
        {
            return RedirectToAction("Index", "Dashboard", new { area = AppRoles.Admin });
        }

        if (await _userManager.IsInRoleAsync(user, AppRoles.Driver))
        {
            return RedirectToAction("Index", "Dashboard", new { area = AppRoles.Driver });
        }

        if (await _userManager.IsInRoleAsync(user, AppRoles.Shipper))
        {
            return RedirectToAction("Index", "Dashboard", new { area = AppRoles.Shipper });
        }

        return RedirectToAction("Index", "Home", new { area = "" });
    }
}
