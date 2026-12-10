namespace TruckLink.Services.Interfaces;

public interface IPricingService
{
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
