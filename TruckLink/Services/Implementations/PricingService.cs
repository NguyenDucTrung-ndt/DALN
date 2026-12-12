using Microsoft.EntityFrameworkCore;
using TruckLink.Data;
using TruckLink.Models.Entities;
using TruckLink.Services.Interfaces;

namespace TruckLink.Services.Implementations;

/// <summary>
/// Tính giá cước vận tải đề xuất dựa trên bảng giá công ty (PricingRules) và quãng đường ước tính.
/// </summary>
public class PricingService : IPricingService
{
    private readonly ApplicationDbContext _dbContext;

    public PricingService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PricingRule?> FindBestRuleAsync(
        int vehicleTypeId,
        int? bodyTypeId,
        decimal minPayloadTons,
        CancellationToken cancellationToken = default)
    {
        var rules = await _dbContext.PricingRules
            .AsNoTracking()
            .Where(r => r.IsActive && r.VehicleTypeId == vehicleTypeId)
            .OrderByDescending(r => r.BodyTypeId.HasValue)
            .ThenBy(r => r.MinPayloadTons)
            .ToListAsync(cancellationToken);

        if (rules.Count == 0)
        {
            return null;
        }

        // Ưu tiên: (1) Khớp đúng BodyTypeId + tải trọng, (2) Khớp BodyTypeId, (3) Khớp tải trọng, (4) Fallback đầu tiên của loại xe
        return (bodyTypeId.HasValue
                ? rules.FirstOrDefault(r => r.BodyTypeId == bodyTypeId && minPayloadTons >= r.MinPayloadTons && minPayloadTons <= r.MaxPayloadTons)
                  ?? rules.FirstOrDefault(r => r.BodyTypeId == bodyTypeId)
                : null)
            ?? rules.FirstOrDefault(r => !r.BodyTypeId.HasValue && minPayloadTons >= r.MinPayloadTons && minPayloadTons <= r.MaxPayloadTons)
            ?? rules.FirstOrDefault(r => minPayloadTons >= r.MinPayloadTons && minPayloadTons <= r.MaxPayloadTons)
            ?? rules.FirstOrDefault(r => !r.BodyTypeId.HasValue)
            ?? rules[0];
    }

    public async Task<PriceEstimateResult> EstimatePriceAsync(
        int vehicleTypeId,
        int? bodyTypeId,
        decimal minPayloadTons,
        decimal? distanceKm,
        CancellationToken cancellationToken = default)
    {
        var matchedRule = await FindBestRuleAsync(vehicleTypeId, bodyTypeId, minPayloadTons, cancellationToken);
        if (matchedRule == null)
        {
            return new PriceEstimateResult(false, 0m, null, 0m, 0m, 0m);
        }

        var km = Math.Max(1m, distanceKm ?? 10m);
        var raw = (matchedRule.BaseFare + matchedRule.PricePerKm * km)
                  * (1m + matchedRule.ColdChainSurchargePercent / 100m);

        // Làm tròn đến 10.000 VNĐ, tối thiểu 300.000 VNĐ
        var rounded = Math.Max(300_000m, Math.Round(raw / 10_000m, MidpointRounding.AwayFromZero) * 10_000m);

        return new PriceEstimateResult(
            true,
            rounded,
            matchedRule.Name,
            matchedRule.BaseFare,
            matchedRule.PricePerKm,
            matchedRule.ColdChainSurchargePercent);
    }
}
