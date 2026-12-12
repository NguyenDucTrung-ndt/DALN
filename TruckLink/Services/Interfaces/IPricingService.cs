using TruckLink.Models.Entities;

namespace TruckLink.Services.Interfaces;

public interface IPricingService
{
    Task<PricingRule?> FindBestRuleAsync(
        int vehicleTypeId,
        int? bodyTypeId,
        decimal minPayloadTons,
        CancellationToken cancellationToken = default);

    Task<PriceEstimateResult> EstimatePriceAsync(
        int vehicleTypeId,
        int? bodyTypeId,
        decimal minPayloadTons,
        decimal? distanceKm,
        CancellationToken cancellationToken = default);
}

public record PriceEstimateResult(
    bool HasRule,
    decimal EstimatedPrice,
    string? RuleName,
    decimal BaseFare,
    decimal PricePerKm,
    decimal SurchargePercent);
