using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckLink.Models.Entities;

namespace TruckLink.Data.Configurations;

public class DriverSettlementConfiguration : IEntityTypeConfiguration<DriverSettlement>
{
    public void Configure(EntityTypeBuilder<DriverSettlement> builder)
    {
        builder.ToTable("DriverSettlements", t =>
        {
            t.HasCheckConstraint("CK_DriverSettlements_Period", "[Month] BETWEEN 1 AND 12 AND [Year] BETWEEN 2020 AND 2100");
        });

        builder.HasIndex(s => new { s.DriverId, s.Year, s.Month }).IsUnique();

        builder.Property(s => s.TotalDistanceKm).HasPrecision(10, 1);
        builder.Property(s => s.BaseSalary).HasPrecision(14, 2);
        builder.Property(s => s.TripAllowanceTotal).HasPrecision(14, 2);
        builder.Property(s => s.Bonus).HasPrecision(14, 2);
        builder.Property(s => s.Deduction).HasPrecision(14, 2);
        builder.Property(s => s.TotalPayable).HasPrecision(14, 2);
        builder.Property(s => s.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(s => s.Driver)
            .WithMany(d => d.Settlements)
            .HasForeignKey(s => s.DriverId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
