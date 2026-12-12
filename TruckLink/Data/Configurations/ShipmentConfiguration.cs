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
            t.HasCheckConstraint("CK_Shipments_PickupLat", "[PickupLatitude] IS NULL OR ([PickupLatitude] >= -90 AND [PickupLatitude] <= 90)");
            t.HasCheckConstraint("CK_Shipments_PickupLng", "[PickupLongitude] IS NULL OR ([PickupLongitude] >= -180 AND [PickupLongitude] <= 180)");
            t.HasCheckConstraint("CK_Shipments_DeliveryLat", "[DeliveryLatitude] IS NULL OR ([DeliveryLatitude] >= -90 AND [DeliveryLatitude] <= 90)");
            t.HasCheckConstraint("CK_Shipments_DeliveryLng", "[DeliveryLongitude] IS NULL OR ([DeliveryLongitude] >= -180 AND [DeliveryLongitude] <= 180)");
            t.HasCheckConstraint("CK_Shipments_PickupCoordsPair", "([PickupLatitude] IS NULL AND [PickupLongitude] IS NULL) OR ([PickupLatitude] IS NOT NULL AND [PickupLongitude] IS NOT NULL)");
            t.HasCheckConstraint("CK_Shipments_DeliveryCoordsPair", "([DeliveryLatitude] IS NULL AND [DeliveryLongitude] IS NULL) OR ([DeliveryLatitude] IS NOT NULL AND [DeliveryLongitude] IS NOT NULL)");
            t.HasCheckConstraint("CK_Shipments_EstimatedDistanceKm", "[EstimatedDistanceKm] IS NULL OR [EstimatedDistanceKm] >= 0");
            t.HasCheckConstraint("CK_Shipments_EstimatedDurationMinutes", "[EstimatedDurationMinutes] IS NULL OR [EstimatedDurationMinutes] >= 0");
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
        builder.Property(s => s.PickupLatitude).HasPrecision(9, 6);
        builder.Property(s => s.PickupLongitude).HasPrecision(9, 6);
        builder.Property(s => s.DeliveryProvince).IsRequired().HasMaxLength(100);
        builder.Property(s => s.DeliveryAddress).IsRequired().HasMaxLength(300);
        builder.Property(s => s.DeliveryLatitude).HasPrecision(9, 6);
        builder.Property(s => s.DeliveryLongitude).HasPrecision(9, 6);
        builder.Property(s => s.EstimatedDistanceKm).HasPrecision(8, 1);
        builder.Property(s => s.OfferedPrice).HasPrecision(14, 2);
        builder.Property(s => s.QuotedPrice).HasPrecision(14, 2);
        builder.Property(s => s.FinalPrice).HasPrecision(14, 2);
        builder.Property(s => s.EarlyBonusPercent).HasPrecision(5, 2);
        builder.Property(s => s.EarlyDeliveryBonus).HasPrecision(14, 2);
        builder.Property(s => s.EarlyInvoiceDiscount).HasPrecision(14, 2);
        builder.Property(s => s.LateDeliveryPenalty).HasPrecision(14, 2);
        builder.Property(s => s.PenaltyWaiveReason).HasMaxLength(500);
        builder.Property(s => s.PenaltyReviewedByUserId).HasMaxLength(450);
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

        builder.HasOne(s => s.PenaltyReviewedByUser)
            .WithMany()
            .HasForeignKey(s => s.PenaltyReviewedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
