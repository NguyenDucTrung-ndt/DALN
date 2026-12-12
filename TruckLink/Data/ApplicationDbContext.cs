using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TruckLink.Models.Entities;

namespace TruckLink.Data;

/// <summary>
/// DbContext chính của hệ thống TruckLink, tích hợp ASP.NET Core Identity và toàn bộ thực thể vận tải.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<Shipper> Shippers => Set<Shipper>();
    public DbSet<VehicleType> VehicleTypes => Set<VehicleType>();
    public DbSet<VehicleBodyType> VehicleBodyTypes => Set<VehicleBodyType>();
    public DbSet<LoadCapacity> LoadCapacities => Set<LoadCapacity>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<DriverDocument> DriverDocuments => Set<DriverDocument>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ShipmentRequirement> ShipmentRequirements => Set<ShipmentRequirement>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<ShipmentStatusHistory> ShipmentStatusHistories => Set<ShipmentStatusHistory>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Complaint> Complaints => Set<Complaint>();
    public DbSet<AdminAuditLog> AdminAuditLogs => Set<AdminAuditLog>();
    public DbSet<PricingRule> PricingRules => Set<PricingRule>();
    public DbSet<VehicleMaintenance> VehicleMaintenances => Set<VehicleMaintenance>();
    public DbSet<TripExpense> TripExpenses => Set<TripExpense>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<DriverSettlement> DriverSettlements => Set<DriverSettlement>();
    public DbSet<DriverWalletTransaction> DriverWalletTransactions => Set<DriverWalletTransaction>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        SeedData.ApplySeedData(builder);
    }
}
