using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckLink.Models.Entities;

namespace TruckLink.Data.Configurations;

public class DriverDocumentConfiguration : IEntityTypeConfiguration<DriverDocument>
{
    public void Configure(EntityTypeBuilder<DriverDocument> builder)
    {
        builder.ToTable("DriverDocuments", t =>
        {
            t.HasCheckConstraint("CK_DriverDocuments_FileSizeBytes", "[FileSizeBytes] > 0");
        });

        builder.Property(dd => dd.FilePath).IsRequired().HasMaxLength(500);
        builder.Property(dd => dd.OriginalFileName).IsRequired().HasMaxLength(255);
        builder.Property(dd => dd.ContentType).IsRequired().HasMaxLength(100);
        builder.Property(dd => dd.ReviewNote).HasMaxLength(500);
        builder.Property(dd => dd.ReviewedByUserId).HasMaxLength(450);
        builder.Property(dd => dd.UploadedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(dd => dd.Driver)
            .WithMany(d => d.Documents)
            .HasForeignKey(dd => dd.DriverId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(dd => dd.Vehicle)
            .WithMany(v => v.Documents)
            .HasForeignKey(dd => dd.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(dd => dd.ReviewedByUser)
            .WithMany()
            .HasForeignKey(dd => dd.ReviewedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
