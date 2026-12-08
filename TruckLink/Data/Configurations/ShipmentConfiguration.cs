using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckLink.Models.Entities;

namespace TruckLink.Data.Configurations;

public class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> builder)
    {
        builder.ToTable("Shipments", t =>
        {
            t.HasCheckConstraint("CK_Shipments_WeightTons", "[WeightTons] > 0");
            t.HasCheckConstraint("CK_Shipments_OfferedPrice", "[OfferedPrice] > 0");
            t.HasCheckConstraint("CK_Shipments_DeliveryAfterPickup", "[ExpectedDeliveryTime] > [PickupTime]");
            t.HasCheckConstraint("CK_Shipments_Quantity", "[Quantity] IS NULL OR [Quantity] > 0");
            t.HasCheckConstraint("CK_Shipments_VolumeM3", "[VolumeM3] IS NULL OR [VolumeM3] > 0");
        });

        builder.HasIndex(s => s.ShipmentCode).IsUnique();
        builder.HasIndex(s => new { s.Status, s.PickupProvince, s.DeliveryProvince, s.PickupTime })
            .HasDatabaseName("IX_Shipments_Marketplace");
        builder.HasIndex(s => new { s.Status, s.CreatedAt })
            .HasDatabaseName("IX_Shipments_Status_CreatedAt");

        builder.Property(s => s.ShipmentCode).IsRequired().HasMaxLength(30);
        builder.Property(s => s.CargoName).IsRequired().HasMaxLength(200);
        builder.Property(s => s.CargoType).IsRequired().HasMaxLength(100);
        builder.Property(s => s.Description).HasMaxLength(2000);
        builder.Property(s => s.QuantityUnit).HasMaxLength(50);
        builder.Property(s => s.WeightTons).HasPrecision(6, 2);
        builder.Property(s => s.CargoDimensions).HasMaxLength(100);
        builder.Property(s => s.VolumeM3).HasPrecision(7, 2);
        builder.Property(s => s.CargoImageUrl).HasMaxLength(500);
        builder.Property(s => s.PickupProvince).IsRequired().HasMaxLength(100);
        builder.Property(s => s.PickupAddress).IsRequired().HasMaxLength(300);
        builder.Property(s => s.DeliveryProvince).IsRequired().HasMaxLength(100);
        builder.Property(s => s.DeliveryAddress).IsRequired().HasMaxLength(300);
        builder.Property(s => s.OfferedPrice).HasPrecision(14, 2);
        builder.Property(s => s.Notes).HasMaxLength(1000);
        builder.Property(s => s.CancellationReason).HasMaxLength(500);
        builder.Property(s => s.CancelledByUserId).HasMaxLength(450);
        builder.Property(s => s.RowVersion).IsRowVersion();
        builder.Property(s => s.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(s => s.Shipper)
            .WithMany(sh => sh.Shipments)
            .HasForeignKey(s => s.ShipperId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.AssignedDriver)
            .WithMany(d => d.AssignedShipments)
            .HasForeignKey(s => s.AssignedDriverId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.AssignedVehicle)
            .WithMany(v => v.AssignedShipments)
            .HasForeignKey(s => s.AssignedVehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.CancelledByUser)
            .WithMany()
            .HasForeignKey(s => s.CancelledByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
