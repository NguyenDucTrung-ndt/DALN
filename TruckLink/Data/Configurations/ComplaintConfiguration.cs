using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckLink.Models.Entities;

namespace TruckLink.Data.Configurations;

public class ComplaintConfiguration : IEntityTypeConfiguration<Complaint>
{
    public void Configure(EntityTypeBuilder<Complaint> builder)
    {
        builder.ToTable("Complaints");

        builder.Property(c => c.ReporterUserId).IsRequired().HasMaxLength(450);
        builder.Property(c => c.AgainstUserId).HasMaxLength(450);
        builder.Property(c => c.Title).IsRequired().HasMaxLength(200);
        builder.Property(c => c.Description).IsRequired().HasMaxLength(2000);
        builder.Property(c => c.EvidenceImageUrl).HasMaxLength(500);
        builder.Property(c => c.ResolutionNote).HasMaxLength(2000);
        builder.Property(c => c.ResolvedByAdminId).HasMaxLength(450);
        builder.Property(c => c.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(c => c.Shipment)
            .WithMany(s => s.Complaints)
            .HasForeignKey(c => c.ShipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.ReporterUser)
            .WithMany()
            .HasForeignKey(c => c.ReporterUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.AgainstUser)
            .WithMany()
            .HasForeignKey(c => c.AgainstUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.ResolvedByAdmin)
            .WithMany()
            .HasForeignKey(c => c.ResolvedByAdminId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
