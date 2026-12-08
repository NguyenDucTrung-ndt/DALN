using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckLink.Models.Entities;

namespace TruckLink.Data.Configurations;

public class ShipmentRequirementConfiguration : IEntityTypeConfiguration<ShipmentRequirement>
{
    public void Configure(EntityTypeBuilder<ShipmentRequirement> builder)
    {
        builder.ToTable("ShipmentRequirements", t =>
        {
            t.HasCheckConstraint("CK_ShipmentRequirements_MinPayloadTons", "[MinPayloadTons] > 0");
            t.HasCheckConstraint("CK_ShipmentRequirements_ContainerSizeFeet", "[RequiredContainerSizeFeet] IS NULL OR [RequiredContainerSizeFeet] IN (20, 40, 45)");
            t.HasCheckConstraint("CK_ShipmentRequirements_Dimensions", "([MinLengthMeters] IS NULL OR [MinLengthMeters] > 0) AND ([MinWidthMeters] IS NULL OR [MinWidthMeters] > 0) AND ([MinHeightMeters] IS NULL OR [MinHeightMeters] > 0)");
            t.HasCheckConstraint("CK_ShipmentRequirements_MinVolumeM3", "[MinVolumeM3] IS NULL OR [MinVolumeM3] > 0");
        });

        builder.HasIndex(sr => sr.ShipmentId).IsUnique();
        builder.Property(sr => sr.MinPayloadTons).HasPrecision(6, 2);
        builder.Property(sr => sr.MinLengthMeters).HasPrecision(5, 2);
        builder.Property(sr => sr.MinWidthMeters).HasPrecision(5, 2);
        builder.Property(sr => sr.MinHeightMeters).HasPrecision(5, 2);
        builder.Property(sr => sr.MinVolumeM3).HasPrecision(7, 2);
        builder.Property(sr => sr.SpecialRequirements).HasMaxLength(1000);

        builder.HasOne(sr => sr.Shipment)
            .WithOne(s => s.Requirement)
            .HasForeignKey<ShipmentRequirement>(sr => sr.ShipmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(sr => sr.RequiredVehicleType)
            .WithMany(vt => vt.ShipmentRequirements)
            .HasForeignKey(sr => sr.RequiredVehicleTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(sr => sr.RequiredBodyType)
            .WithMany(bt => bt.ShipmentRequirements)
            .HasForeignKey(sr => sr.RequiredBodyTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
