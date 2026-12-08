using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckLink.Models.Entities;

namespace TruckLink.Data.Configurations;

public class VehicleCatalogConfiguration :
    IEntityTypeConfiguration<VehicleType>,
    IEntityTypeConfiguration<VehicleBodyType>,
    IEntityTypeConfiguration<LoadCapacity>
{
    public void Configure(EntityTypeBuilder<VehicleType> builder)
    {
        builder.ToTable("VehicleTypes");
        builder.HasIndex(vt => vt.Code).IsUnique();
        builder.Property(vt => vt.Code).IsRequired().HasMaxLength(50);
        builder.Property(vt => vt.Name).IsRequired().HasMaxLength(100);
        builder.Property(vt => vt.Description).HasMaxLength(300);
        builder.Property(vt => vt.IsActive).HasDefaultValue(true).HasSentinel(false);
    }

    public void Configure(EntityTypeBuilder<VehicleBodyType> builder)
    {
        builder.ToTable("VehicleBodyTypes");
        builder.HasIndex(bt => bt.Code).IsUnique();
        builder.Property(bt => bt.Code).IsRequired().HasMaxLength(50);
        builder.Property(bt => bt.Name).IsRequired().HasMaxLength(100);
        builder.Property(bt => bt.Description).HasMaxLength(300);
        builder.Property(bt => bt.IsActive).HasDefaultValue(true).HasSentinel(false);
    }

    public void Configure(EntityTypeBuilder<LoadCapacity> builder)
    {
        builder.ToTable("LoadCapacities", t =>
        {
            t.HasCheckConstraint("CK_LoadCapacities_WeightTons", "[WeightTons] > 0");
        });

        builder.HasIndex(lc => lc.WeightTons).IsUnique();
        builder.Property(lc => lc.Label).IsRequired().HasMaxLength(50);
        builder.Property(lc => lc.WeightTons).HasPrecision(6, 2);
        builder.Property(lc => lc.IsActive).HasDefaultValue(true).HasSentinel(false);
    }
}
