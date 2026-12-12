using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckLink.Models.Entities;

namespace TruckLink.Data.Configurations;

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices", t =>
        {
            t.HasCheckConstraint("CK_Invoices_Amount", "[Amount] > 0 AND [PaidAmount] >= 0 AND [PaidAmount] <= [Amount]");
        });

        builder.HasIndex(i => i.InvoiceNumber).IsUnique();
        builder.HasIndex(i => i.ShipmentId).IsUnique();

        builder.Property(i => i.InvoiceNumber).IsRequired().HasMaxLength(40);
        builder.Property(i => i.BaseFreightAmount).HasPrecision(14, 2);
        builder.Property(i => i.EarlyDiscountAmount).HasPrecision(14, 2);
        builder.Property(i => i.Amount).HasPrecision(14, 2);
        builder.Property(i => i.PaidAmount).HasPrecision(14, 2);
        builder.Property(i => i.Note).HasMaxLength(500);
        builder.Property(i => i.IssuedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(i => i.Shipment)
            .WithOne(s => s.Invoice)
            .HasForeignKey<Invoice>(i => i.ShipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Shipper)
            .WithMany()
            .HasForeignKey(i => i.ShipperId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
