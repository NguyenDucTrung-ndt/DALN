using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckLink.Models.Entities;

namespace TruckLink.Data.Configurations;

public class AdminAuditLogConfiguration : IEntityTypeConfiguration<AdminAuditLog>
{
    public void Configure(EntityTypeBuilder<AdminAuditLog> builder)
    {
        builder.ToTable("AdminAuditLogs");

        builder.HasIndex(a => a.CreatedAt)
            .HasDatabaseName("IX_AdminAuditLogs_CreatedAt");

        builder.Property(a => a.AdminUserId).IsRequired().HasMaxLength(450);
        builder.Property(a => a.Action).IsRequired().HasMaxLength(100);
        builder.Property(a => a.TargetEntity).IsRequired().HasMaxLength(100);
        builder.Property(a => a.TargetEntityId).IsRequired().HasMaxLength(100);
        builder.Property(a => a.Reason).HasMaxLength(500);
        builder.Property(a => a.IpAddress).HasMaxLength(45);
        builder.Property(a => a.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(a => a.AdminUser)
            .WithMany(u => u.AdminAuditLogs)
            .HasForeignKey(a => a.AdminUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
