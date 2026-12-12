using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckLink.Models.Entities;

namespace TruckLink.Data.Configurations;

public class DriverConfiguration : IEntityTypeConfiguration<Driver>
{
    public void Configure(EntityTypeBuilder<Driver> builder)
    {
        builder.ToTable("Drivers", t =>
        {
            t.HasCheckConstraint("CK_Drivers_YearsOfExperience", "[YearsOfExperience] IS NULL OR [YearsOfExperience] >= 0");
            t.HasCheckConstraint("CK_Drivers_AverageRating", "[AverageRating] >= 0 AND [AverageRating] <= 5");
            t.HasCheckConstraint("CK_Drivers_CompletedTripsCount", "[CompletedTripsCount] >= 0");
            t.HasCheckConstraint("CK_Drivers_WalletBalance", "[WalletBalance] >= 0");
        });

        builder.HasIndex(d => d.UserId).IsUnique();
        builder.HasIndex(d => d.EmployeeCode)
            .HasDatabaseName("UX_Drivers_EmployeeCode")
            .IsUnique()
            .HasFilter("[EmployeeCode] IS NOT NULL");

        builder.Property(d => d.UserId).IsRequired().HasMaxLength(450);
        builder.Property(d => d.IdentityNumber).HasMaxLength(20);
        builder.Property(d => d.LicenseNumber).HasMaxLength(30);
        builder.Property(d => d.LicenseClass).HasMaxLength(10);
        builder.Property(d => d.RejectionReason).HasMaxLength(500);
        builder.Property(d => d.VerifiedByUserId).HasMaxLength(450);
        builder.Property(d => d.AverageRating).HasPrecision(3, 2);
        builder.Property(d => d.EmployeeCode).HasMaxLength(30);
        builder.Property(d => d.BaseDepot).HasMaxLength(100);
        builder.Property(d => d.BaseSalary).HasPrecision(14, 2);
        builder.Property(d => d.TripAllowanceRate).HasPrecision(14, 2);
        builder.Property(d => d.WalletBalance).HasPrecision(14, 2);
        builder.Property(d => d.RowVersion).IsRowVersion();
        builder.Property(d => d.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(d => d.User)
            .WithOne(u => u.Driver)
            .HasForeignKey<Driver>(d => d.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.VerifiedByUser)
            .WithMany()
            .HasForeignKey(d => d.VerifiedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
