using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckLink.Models.Entities;
using TruckLink.Models.Enums;

namespace TruckLink.Data.Configurations;

public class TripExpenseConfiguration : IEntityTypeConfiguration<TripExpense>
{
    public void Configure(EntityTypeBuilder<TripExpense> builder)
    {
        builder.ToTable("TripExpenses", t =>
        {
            t.HasCheckConstraint("CK_TripExpenses_Amount", "[Amount] > 0");
        });

        builder.HasIndex(e => e.ShipmentId);
        builder.HasIndex(e => new { e.ApprovalStatus, e.Category });

        builder.Property(e => e.Amount).HasPrecision(14, 2);
        builder.Property(e => e.Note).HasMaxLength(500);
        builder.Property(e => e.ReceiptImageUrl).HasMaxLength(500);
        builder.Property(e => e.RecordedByUserId).IsRequired().HasMaxLength(450);
        builder.Property(e => e.ApprovalStatus)
            .HasDefaultValue(ExpenseApprovalStatus.Approved)
            .HasSentinel((ExpenseApprovalStatus)255);
        builder.Property(e => e.ApprovedByUserId).HasMaxLength(450);
        builder.Property(e => e.RejectionReason).HasMaxLength(500);
        builder.Property(e => e.RowVersion).IsRowVersion();
        builder.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(e => e.Shipment)
            .WithMany(s => s.Expenses)
            .HasForeignKey(e => e.ShipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.RecordedByUser)
            .WithMany()
            .HasForeignKey(e => e.RecordedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.ApprovedByUser)
            .WithMany()
            .HasForeignKey(e => e.ApprovedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
