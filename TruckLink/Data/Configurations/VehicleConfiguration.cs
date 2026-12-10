using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckLink.Models.Entities;

namespace TruckLink.Data.Configurations;

public class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.ToTable("Vehicles", t =>
        {
            t.HasCheckConstraint("CK_Vehicles_PayloadCapacityTons", "[PayloadCapacityTons] > 0");
            t.HasCheckConstraint("CK_Vehicles_ContainerSizeFeet", "[ContainerSizeFeet] IS NULL OR [ContainerSizeFeet] IN (20, 40, 45)");
            t.HasCheckConstraint("CK_Vehicles_Dimensions", "([LengthMeters] IS NULL OR [LengthMeters] > 0) AND ([WidthMeters] IS NULL OR [WidthMeters] > 0) AND ([HeightMeters] IS NULL OR [HeightMeters] > 0)");
            t.HasCheckConstraint("CK_Vehicles_CargoVolumeM3", "[CargoVolumeM3] IS NULL OR [CargoVolumeM3] > 0");
            t.HasCheckConstraint("CK_Vehicles_ManufactureYear", "[ManufactureYear] IS NULL OR ([ManufactureYear] BETWEEN 1980 AND 2100)");
        });

        builder.HasIndex(v => v.LicensePlate)
            .HasDatabaseName("UX_Vehicles_LicensePlate_Active")
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasIndex(v => new { v.DriverId, v.VerificationStatus, v.IsDeleted })
            .HasDatabaseName("IX_Vehicles_Driver_Status_Deleted");
        builder.HasIndex(v => new { v.OperationalStatus, v.IsDeleted })
            .HasDatabaseName("IX_Vehicles_Operational_Deleted");

        builder.Property(v => v.DriverId).IsRequired(false);
        builder.Property(v => v.LicensePlate).IsRequired().HasMaxLength(20);
        builder.Property(v => v.PayloadCapacityTons).HasPrecision(6, 2);
        builder.Property(v => v.LengthMeters).HasPrecision(5, 2);
        builder.Property(v => v.WidthMeters).HasPrecision(5, 2);
        builder.Property(v => v.HeightMeters).HasPrecision(5, 2);
        builder.Property(v => v.CargoVolumeM3).HasPrecision(7, 2);
        builder.Property(v => v.Brand).HasMaxLength(100);
        builder.Property(v => v.HomeDepot).HasMaxLength(100);
        builder.Property(v => v.VehicleImageUrl).HasMaxLength(500);
        builder.Property(v => v.RegistrationCertUrl).HasMaxLength(500);
        builder.Property(v => v.InspectionCertUrl).HasMaxLength(500);
        builder.Property(v => v.RejectionReason).HasMaxLength(500);
        builder.Property(v => v.VerifiedByUserId).HasMaxLength(450);
        builder.Property(v => v.IsAvailable).HasDefaultValue(true).HasSentinel(false);
        builder.Property(v => v.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(v => v.Driver)
            .WithMany(d => d.Vehicles)
            .HasForeignKey(v => v.DriverId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.VehicleType)
            .WithMany(vt => vt.Vehicles)
            .HasForeignKey(v => v.VehicleTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.BodyType)
            .WithMany(bt => bt.Vehicles)
            .HasForeignKey(v => v.BodyTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.LoadCapacity)
            .WithMany(lc => lc.Vehicles)
            .HasForeignKey(v => v.LoadCapacityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.VerifiedByUser)
            .WithMany()
            .HasForeignKey(v => v.VerifiedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
