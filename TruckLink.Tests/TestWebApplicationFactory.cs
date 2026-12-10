using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TruckLink.Data;

namespace TruckLink.Tests;

public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string TestConnectionString =
        "Server=.\\SQLEXPRESS;Database=TruckLinkDb_Test;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";

    public const string TestAdminEmail = "test-admin@trucklink.vn";
    public const string TestAdminPassword = "AdminTest@2026!Strong";

    private static readonly object InitLock = new();
    private static bool _dbInitialized;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = TestConnectionString,
                ["AdminSeed:Email"] = TestAdminEmail,
                ["AdminSeed:Password"] = TestAdminPassword,
                ["AdminSeed:FullName"] = "Admin Kiểm Thử",
                ["FleetDemoSeed:Enabled"] = "false"
            });
        });

        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(TestConnectionString));

            lock (InitLock)
            {
                if (!_dbInitialized)
                {
                    using var sp = services.BuildServiceProvider();
                    using var scope = sp.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    db.Database.EnsureDeleted();
                    db.Database.Migrate();
                    _dbInitialized = true;
                }
            }
        });
    }

    public HttpClient CreateAutoClient(bool allowAutoRedirect = false)
    {
        return CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = allowAutoRedirect,
            HandleCookies = true,
            BaseAddress = new Uri("https://localhost")
        });
    }
}
