using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckLink.Models.Entities;

namespace TruckLink.Data.Configurations;

public class PricingRuleConfiguration : IEntityTypeConfiguration<PricingRule>
{
    public void Configure(EntityTypeBuilder<PricingRule> builder)
    {
        builder.ToTable("PricingRules", t =>
        {
            t.HasCheckConstraint("CK_PricingRules_PayloadRange", "[MinPayloadTons] >= 0 AND [MaxPayloadTons] >= [MinPayloadTons]");
            t.HasCheckConstraint("CK_PricingRules_Prices", "[BaseFare] >= 0 AND [PricePerKm] >= 0 AND [ColdChainSurchargePercent] >= 0");
            t.HasCheckConstraint("CK_PricingRules_Sla", "[EarlyBonusPercentPerHour] >= 0 AND [EarlyBonusMaxPercent] >= 0 AND [LateReviewThresholdHours] >= 0 AND [LatePenaltyPerHour] >= 0");
        });

        builder.Property(p => p.Name).IsRequired().HasMaxLength(150);
        builder.Property(p => p.MinPayloadTons).HasPrecision(6, 2);
        builder.Property(p => p.MaxPayloadTons).HasPrecision(6, 2);
        builder.Property(p => p.BaseFare).HasPrecision(14, 2);
        builder.Property(p => p.PricePerKm).HasPrecision(12, 2);
        builder.Property(p => p.ColdChainSurchargePercent).HasPrecision(5, 2);
        builder.Property(p => p.EarlyBonusPercentPerHour).HasPrecision(5, 2).HasDefaultValue(1.00m).HasSentinel(-1m);
        builder.Property(p => p.EarlyBonusMaxPercent).HasPrecision(5, 2).HasDefaultValue(15.00m).HasSentinel(-1m);
        builder.Property(p => p.LateReviewThresholdHours).HasDefaultValue(3).HasSentinel(-1);
        builder.Property(p => p.LatePenaltyPerHour).HasPrecision(12, 2).HasDefaultValue(30_000m).HasSentinel(-1m);
        builder.Property(p => p.IsActive).HasDefaultValue(true).HasSentinel(false);
        builder.Property(p => p.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(p => p.VehicleType)
            .WithMany()
            .HasForeignKey(p => p.VehicleTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.BodyType)
            .WithMany()
            .HasForeignKey(p => p.BodyTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
