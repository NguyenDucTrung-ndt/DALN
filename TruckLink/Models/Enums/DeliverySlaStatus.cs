namespace TruckLink.Models.Enums;

/// <summary>
/// Trạng thái đánh giá SLA giao hàng đúng hạn / sớm / quá hạn của chuyến.
/// </summary>
public enum DeliverySlaStatus : byte
{
    None = 0,
    OnTime = 1,
    Early = 2,
    LateUnderReview = 3,
    LatePenalized = 4,
    LateWaived = 5
}
