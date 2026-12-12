using TruckLink.Models.Enums;

namespace TruckLink.Helpers;

public sealed record SlaEvaluationResult(
    DeliverySlaStatus SlaStatus,
    int DiffMinutes,
    int EarlyHours,
    decimal EarlyBonusPercent,
    decimal EarlyDeliveryBonus,
    decimal EarlyInvoiceDiscount,
    int LateHours,
    decimal LateDeliveryPenalty,
    string SummaryNote);

/// <summary>
/// Chuẩn hóa hiển thị & công thức đánh giá SLA giao trước hạn / đúng hạn / quá hạn và kiểm duyệt ví.
/// </summary>
public static class DeliverySlaHelper
{
    public const decimal DefaultEarlyBonusPercentPerHour = 1.00m;
    public const decimal DefaultEarlyBonusMaxPercent = 15.00m;
    public const int DefaultLateReviewThresholdHours = 3;
    public const decimal DefaultLatePenaltyPerHour = 30_000m;

    /// <summary>
    /// Đánh giá SLA dựa trên thời điểm giao hàng thực tế (chuyển sang giờ địa phương để khớp datetime-local ExpectedDeliveryTime).
    /// </summary>
    public static SlaEvaluationResult Evaluate(
        DateTime expectedDeliveryLocal,
        DateTime deliveredUtc,
        decimal baseFreight,
        decimal earlyPercentPerHour = DefaultEarlyBonusPercentPerHour,
        decimal earlyMaxPercent = DefaultEarlyBonusMaxPercent,
        int lateReviewThresholdHours = DefaultLateReviewThresholdHours,
        decimal latePenaltyPerHour = DefaultLatePenaltyPerHour)
    {
        var deliveredLocal = deliveredUtc.Kind == DateTimeKind.Local
            ? deliveredUtc
            : deliveredUtc.ToLocalTime();

        var expectedLocal = expectedDeliveryLocal.Kind == DateTimeKind.Utc
            ? expectedDeliveryLocal.ToLocalTime()
            : DateTime.SpecifyKind(expectedDeliveryLocal, DateTimeKind.Local);

        var diffMinutes = (int)Math.Round((expectedLocal - deliveredLocal).TotalMinutes, MidpointRounding.AwayFromZero);

        if (diffMinutes >= 60)
        {
            var earlyHours = diffMinutes / 60;
            var pct = Math.Min(earlyHours * Math.Max(0m, earlyPercentPerHour), Math.Max(0m, earlyMaxPercent));
            var bonus = Math.Round(Math.Max(0m, baseFreight) * pct / 100m, 0, MidpointRounding.AwayFromZero);
            var discount = Math.Min(bonus, Math.Max(0m, baseFreight - 1_000m));

            return new SlaEvaluationResult(
                DeliverySlaStatus.Early,
                diffMinutes,
                earlyHours,
                pct,
                bonus,
                discount,
                0,
                0m,
                $"Giao trước hạn {earlyHours} giờ ({diffMinutes} phút): thưởng tài xế {pct:0.#}% ({bonus:N0} VNĐ) và giảm trừ hóa đơn khách {discount:N0} VNĐ.");
        }

        if (diffMinutes >= 0)
        {
            return new SlaEvaluationResult(
                DeliverySlaStatus.OnTime,
                diffMinutes,
                0, 0m, 0m, 0m,
                0, 0m,
                "Giao hàng đúng hạn theo cam kết.");
        }

        var lateMinutes = -diffMinutes;
        var lateHours = Math.Max(1, (int)Math.Ceiling(lateMinutes / 60.0));
        var reviewLimitMinutes = Math.Max(0, lateReviewThresholdHours) * 60;

        if (lateMinutes <= reviewLimitMinutes)
        {
            return new SlaEvaluationResult(
                DeliverySlaStatus.LateUnderReview,
                diffMinutes,
                0, 0m, 0m, 0m,
                lateHours,
                0m,
                $"Giao quá hạn {lateMinutes} phút (≤ {lateReviewThresholdHours} giờ): đưa vào diện Điều phối/Admin xem xét miễn hoặc áp phạt.");
        }

        var penalty = lateHours * Math.Max(0m, latePenaltyPerHour);
        return new SlaEvaluationResult(
            DeliverySlaStatus.LatePenalized,
            diffMinutes,
            0, 0m, 0m, 0m,
            lateHours,
            penalty,
            $"Giao quá hạn {lateMinutes} phút ({lateHours} giờ > {lateReviewThresholdHours} giờ): tạm khấu trừ phạt {penalty:N0} VNĐ ({latePenaltyPerHour:N0} VNĐ/giờ). Có thể đề nghị miễn trừ nếu bất khả kháng.");
    }

    public static (string BadgeClass, string Label) GetSlaBadge(DeliverySlaStatus status) => status switch
    {
        DeliverySlaStatus.OnTime => ("bg-success", "Đúng hạn"),
        DeliverySlaStatus.Early => ("bg-primary", "Giao trước hạn (Thưởng %)"),
        DeliverySlaStatus.LateUnderReview => ("bg-warning text-dark", "Trễ ≤ 3h (Chờ xem xét)"),
        DeliverySlaStatus.LatePenalized => ("bg-danger", "Quá hạn (Áp phạt)"),
        DeliverySlaStatus.LateWaived => ("bg-info text-dark", "Trễ đã miễn phạt"),
        _ => ("bg-secondary", "Chưa đánh giá")
    };

    public static (string BadgeClass, string Label) GetExpenseApprovalBadge(ExpenseApprovalStatus status) => status switch
    {
        ExpenseApprovalStatus.Pending => ("bg-warning text-dark", "Chờ điều phối duyệt"),
        ExpenseApprovalStatus.Approved => ("bg-success", "Đã duyệt / Cộng ví"),
        ExpenseApprovalStatus.Rejected => ("bg-danger", "Từ chối"),
        _ => ("bg-secondary", "Không xác định")
    };

    public static string GetWaiveCategoryLabel(PenaltyWaiveReasonCategory category) => category switch
    {
        PenaltyWaiveReasonCategory.VehicleBreakdown => "Hỏng xe / Sự cố kỹ thuật",
        PenaltyWaiveReasonCategory.TrafficJam => "Kẹt xe / Tai nạn giao thông",
        PenaltyWaiveReasonCategory.WeatherDisaster => "Bão lũ / Thời tiết xấu / Thiên tai",
        PenaltyWaiveReasonCategory.CustomerWarehouseDelay => "Kho khách chờ bốc dỡ / Nhập kho chậm",
        PenaltyWaiveReasonCategory.PoliceOrInspection => "Kiểm tra hành chính / Giờ cấm tải",
        _ => "Lý do bất khả kháng khác"
    };

    public static string GetWalletTypeLabel(WalletTransactionType type) => type switch
    {
        WalletTransactionType.TollReimbursement => "Hoàn ứng cầu đường / BOT",
        WalletTransactionType.Payout => "Chi trả / Tất toán ví",
        _ => "Điều chỉnh ví"
    };
}
