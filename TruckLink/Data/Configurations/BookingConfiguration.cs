using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckLink.Models.Entities;

namespace TruckLink.Data.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings", t =>
        {
            t.HasCheckConstraint("CK_Bookings_AcceptedPrice", "[AcceptedPrice] > 0");
        });

        builder.HasIndex(b => b.ShipmentId)
            .HasDatabaseName("UX_Bookings_Shipment_Active")
            .IsUnique()
            .HasFilter("[Status] IN (1, 2)");

        builder.Property(b => b.AcceptedPrice).HasPrecision(14, 2);
        builder.Property(b => b.CancellationReason).HasMaxLength(500);
        builder.Property(b => b.AssignedByUserId).HasMaxLength(450);
        builder.Property(b => b.DispatchNote).HasMaxLength(500);
        builder.Property(b => b.BookedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(b => b.Shipment)
            .WithMany(s => s.Bookings)
            .HasForeignKey(b => b.ShipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Driver)
            .WithMany(d => d.Bookings)
            .HasForeignKey(b => b.DriverId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Vehicle)
            .WithMany(v => v.Bookings)
            .HasForeignKey(b => b.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.AssignedByUser)
            .WithMany()
            .HasForeignKey(b => b.AssignedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
