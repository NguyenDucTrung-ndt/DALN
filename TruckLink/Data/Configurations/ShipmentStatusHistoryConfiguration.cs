using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckLink.Models.Entities;

namespace TruckLink.Data.Configurations;

public class ShipmentStatusHistoryConfiguration : IEntityTypeConfiguration<ShipmentStatusHistory>
{
    public void Configure(EntityTypeBuilder<ShipmentStatusHistory> builder)
    {
        builder.ToTable("ShipmentStatusHistories");

        builder.HasIndex(h => new { h.ShipmentId, h.ChangedAt })
            .HasDatabaseName("IX_ShipmentStatusHistories_Shipment_ChangedAt");

        builder.Property(h => h.ChangedByUserId).IsRequired().HasMaxLength(450);
        builder.Property(h => h.Note).HasMaxLength(1000);
        builder.Property(h => h.ProofImageUrl).HasMaxLength(500);
        builder.Property(h => h.ChangedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(h => h.Shipment)
            .WithMany(s => s.StatusHistories)
            .HasForeignKey(h => h.ShipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(h => h.ChangedByUser)
            .WithMany()
            .HasForeignKey(h => h.ChangedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
