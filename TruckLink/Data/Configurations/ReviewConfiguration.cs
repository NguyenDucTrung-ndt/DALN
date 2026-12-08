using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckLink.Models.Entities;

namespace TruckLink.Data.Configurations;

public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.ToTable("Reviews", t =>
        {
            t.HasCheckConstraint("CK_Reviews_Rating", "[Rating] BETWEEN 1 AND 5");
            t.HasCheckConstraint("CK_Reviews_DistinctUsers", "[ReviewerUserId] <> [RevieweeUserId]");
        });

        builder.HasIndex(r => new { r.ShipmentId, r.ReviewerUserId })
            .HasDatabaseName("UX_Reviews_Shipment_Reviewer")
            .IsUnique();

        builder.Property(r => r.ReviewerUserId).IsRequired().HasMaxLength(450);
        builder.Property(r => r.RevieweeUserId).IsRequired().HasMaxLength(450);
        builder.Property(r => r.Comment).HasMaxLength(1000);
        builder.Property(r => r.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(r => r.Shipment)
            .WithMany(s => s.Reviews)
            .HasForeignKey(r => r.ShipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.ReviewerUser)
            .WithMany()
            .HasForeignKey(r => r.ReviewerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.RevieweeUser)
            .WithMany()
            .HasForeignKey(r => r.RevieweeUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
