using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TruckLink.Data;
using TruckLink.Hubs;
using TruckLink.Models.Entities;
using TruckLink.Services.Implementations;
using TruckLink.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Chưa cấu hình chuỗi kết nối 'ConnectionStrings:DefaultConnection' (sử dụng dotnet user-secrets hoặc biến môi trường).");
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;

        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.AllowedForNewUsers = true;

        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<VietnameseIdentityErrorDescriber>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.Name = "TruckLink.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
});

builder.Services.AddScoped<IFileStorageService, LocalFileStorageService>();
builder.Services.AddScoped<IVehicleMatchingService, VehicleMatchingService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IShipmentLifecycleService, ShipmentLifecycleService>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<IPricingService, PricingService>();
builder.Services.AddScoped<IDispatchService, DispatchService>();
builder.Services.AddScoped<IDriverWalletService, DriverWalletService>();

builder.Services.AddSignalR();
builder.Services.AddHttpClient("ArcGisGeocode", client =>
{
    client.BaseAddress = new Uri("https://geocode.arcgis.com/arcgis/rest/services/World/GeocodeServer/");
    client.Timeout = TimeSpan.FromSeconds(6);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("TruckLinkApp/1.0 (+https://github.com/NguyenDucTrung-ndt/DALN)");
    client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("vi,en;q=0.8");
});
builder.Services.AddHttpClient("Nominatim", client =>
{
    client.BaseAddress = new Uri("https://nominatim.openstreetmap.org/");
    client.Timeout = TimeSpan.FromSeconds(6);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("TruckLinkApp/1.0 (+https://github.com/NguyenDucTrung-ndt/DALN)");
    client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("vi,en;q=0.8");
});
builder.Services.AddHttpClient("OsrmPrimary", client =>
{
    client.BaseAddress = new Uri("https://router.project-osrm.org/");
    client.Timeout = TimeSpan.FromSeconds(8);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("TruckLinkApp/1.0 (+https://github.com/NguyenDucTrung-ndt/DALN)");
});
builder.Services.AddHttpClient("OsrmFallback", client =>
{
    client.BaseAddress = new Uri("https://routing.openstreetmap.de/routed-car/");
    client.Timeout = TimeSpan.FromSeconds(8);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("TruckLinkApp/1.0 (+https://github.com/NguyenDucTrung-ndt/DALN)");
});
builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapHub<TruckLinkHub>("/hubs/trucklink");

await AdminBootstrapper.EnsureAdminAsync(app.Services);
await FleetDemoSeeder.SeedAsync(app.Services);

app.Run();

public partial class Program { }
