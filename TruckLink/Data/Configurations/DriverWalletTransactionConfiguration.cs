using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckLink.Models.Entities;

namespace TruckLink.Data.Configurations;

public class DriverWalletTransactionConfiguration : IEntityTypeConfiguration<DriverWalletTransaction>
{
    public void Configure(EntityTypeBuilder<DriverWalletTransaction> builder)
    {
        builder.ToTable("DriverWalletTransactions", t =>
        {
            t.HasCheckConstraint("CK_DriverWalletTransactions_Amount", "[Amount] <> 0");
            t.HasCheckConstraint("CK_DriverWalletTransactions_Balances", "[BalanceBefore] >= 0 AND [BalanceAfter] >= 0");
        });

        builder.HasIndex(x => new { x.DriverId, x.CreatedAt });
        builder.HasIndex(x => x.TripExpenseId)
            .HasDatabaseName("UX_DriverWalletTransactions_TripExpenseId")
            .IsUnique()
            .HasFilter("[TripExpenseId] IS NOT NULL");

        builder.Property(x => x.Amount).HasPrecision(14, 2);
        builder.Property(x => x.BalanceBefore).HasPrecision(14, 2);
        builder.Property(x => x.BalanceAfter).HasPrecision(14, 2);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(500);
        builder.Property(x => x.CreatedByUserId).IsRequired().HasMaxLength(450);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(x => x.Driver)
            .WithMany(d => d.WalletTransactions)
            .HasForeignKey(x => x.DriverId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Shipment)
            .WithMany()
            .HasForeignKey(x => x.ShipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.TripExpense)
            .WithMany()
            .HasForeignKey(x => x.TripExpenseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
