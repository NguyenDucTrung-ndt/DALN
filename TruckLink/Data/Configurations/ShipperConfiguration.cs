using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckLink.Models.Entities;

namespace TruckLink.Data.Configurations;

public class ShipperConfiguration : IEntityTypeConfiguration<Shipper>
{
    public void Configure(EntityTypeBuilder<Shipper> builder)
    {
        builder.ToTable("Shippers", t =>
        {
            t.HasCheckConstraint("CK_Shippers_AverageRating", "[AverageRating] >= 0 AND [AverageRating] <= 5");
        });

        builder.HasIndex(s => s.UserId).IsUnique();
        builder.Property(s => s.UserId).IsRequired().HasMaxLength(450);
        builder.Property(s => s.CompanyName).HasMaxLength(200);
        builder.Property(s => s.TaxCode).HasMaxLength(30);
        builder.Property(s => s.BusinessAddress).IsRequired().HasMaxLength(300);
        builder.Property(s => s.ContactPhone).IsRequired().HasMaxLength(20);
        builder.Property(s => s.RejectionReason).HasMaxLength(500);
        builder.Property(s => s.VerifiedByUserId).HasMaxLength(450);
        builder.Property(s => s.AverageRating).HasPrecision(3, 2);
        builder.Property(s => s.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(s => s.User)
            .WithOne(u => u.Shipper)
            .HasForeignKey<Shipper>(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.VerifiedByUser)
            .WithMany()
            .HasForeignKey(s => s.VerifiedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
