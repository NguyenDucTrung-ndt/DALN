using System.Globalization;
using System.Text;
using TruckLink.Constants;
using TruckLink.Models.Entities;

namespace TruckLink.Helpers;

/// <summary>
/// Tiện ích xử lý tọa độ bản đồ, tính khoảng cách ước tính, chuẩn hóa Tỉnh/Thành và tạo liên kết chỉ đường Google Maps.
/// </summary>
public static class MapHelper
{
    public static string FormatCoord(decimal? value)
    {
        return value.HasValue
            ? value.Value.ToString("0.######", CultureInfo.InvariantCulture)
            : string.Empty;
    }

    public static string GetGoogleMapsDirectionsUrl(decimal? lat, decimal? lng, string? address, string? province)
    {
        var destination = lat.HasValue && lng.HasValue
            ? $"{FormatCoord(lat)},{FormatCoord(lng)}"
            : Uri.EscapeDataString(BuildFullAddress(address, province));

        return $"https://www.google.com/maps/dir/?api=1&destination={destination}&travelmode=driving";
    }

    public static string GetGoogleMapsRouteUrl(Shipment shipment)
    {
        var origin = shipment.PickupLatitude.HasValue && shipment.PickupLongitude.HasValue
            ? $"{FormatCoord(shipment.PickupLatitude)},{FormatCoord(shipment.PickupLongitude)}"
            : Uri.EscapeDataString(BuildFullAddress(shipment.PickupAddress, shipment.PickupProvince));

        var destination = shipment.DeliveryLatitude.HasValue && shipment.DeliveryLongitude.HasValue
            ? $"{FormatCoord(shipment.DeliveryLatitude)},{FormatCoord(shipment.DeliveryLongitude)}"
            : Uri.EscapeDataString(BuildFullAddress(shipment.DeliveryAddress, shipment.DeliveryProvince));

        return $"https://www.google.com/maps/dir/?api=1&origin={origin}&destination={destination}&travelmode=driving";
    }

    public static double? CalculateDistanceKm(decimal? lat1, decimal? lng1, decimal? lat2, decimal? lng2)
    {
        if (!lat1.HasValue || !lng1.HasValue || !lat2.HasValue || !lng2.HasValue)
        {
            return null;
        }

        const double earthRadiusKm = 6371.0;
        var dLat = DegreesToRadians((double)(lat2.Value - lat1.Value));
        var dLon = DegreesToRadians((double)(lng2.Value - lng1.Value));

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
            + Math.Cos(DegreesToRadians((double)lat1.Value))
            * Math.Cos(DegreesToRadians((double)lat2.Value))
            * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return Math.Round(earthRadiusKm * c, 1, MidpointRounding.AwayFromZero);
    }

    public static string FormatDuration(int? minutes)
    {
        if (!minutes.HasValue || minutes.Value <= 0)
        {
            return string.Empty;
        }

        var hours = minutes.Value / 60;
        var mins = minutes.Value % 60;
        if (hours == 0)
        {
            return $"{mins} phút";
        }

        return mins == 0 ? $"{hours} giờ" : $"{hours} giờ {mins} phút";
    }

    public static string? MatchVietnamProvince(string? rawProvince)
    {
        if (string.IsNullOrWhiteSpace(rawProvince))
        {
            return null;
        }

        var normalizedInput = NormalizeProvinceKey(rawProvince);
        if (string.IsNullOrWhiteSpace(normalizedInput))
        {
            return null;
        }

        if (normalizedInput is "ho chi minh" or "ho chi minh city" or "sai gon" or "saigon" or "hcm")
        {
            return "TP. Hồ Chí Minh";
        }

        if (normalizedInput is "hue" or "thua thien hue" or "thua thien - hue")
        {
            return "Thừa Thiên Huế";
        }

        if (normalizedInput is "ba ria vung tau" or "ba ria - vung tau" or "vung tau")
        {
            return "Bà Rịa - Vũng Tàu";
        }

        if (normalizedInput is "ha noi" or "hanoi")
        {
            return "Hà Nội";
        }

        if (normalizedInput is "hai phong" or "haiphong")
        {
            return "Hải Phòng";
        }

        if (normalizedInput is "da nang" or "danang")
        {
            return "Đà Nẵng";
        }

        if (normalizedInput is "can tho" or "cantho")
        {
            return "Cần Thơ";
        }

        foreach (var province in VietnamProvinces.All)
        {
            if (NormalizeProvinceKey(province) == normalizedInput)
            {
                return province;
            }
        }

        return null;
    }

    private static string BuildFullAddress(string? address, string? province)
    {
        var parts = new[] { address?.Trim(), province?.Trim(), "Việt Nam" }
            .Where(p => !string.IsNullOrWhiteSpace(p));
        return string.Join(", ", parts);
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180.0;

    private static string NormalizeProvinceKey(string input)
    {
        var stripped = RemoveDiacritics(input)
            .Replace("–", "-")
            .Replace("—", "-")
            .ToLowerInvariant()
            .Trim();

        foreach (var prefix in new[] { "thanh pho ", "tp. ", "tp ", "thu do ", "tinh ", "city of " })
        {
            if (stripped.StartsWith(prefix, StringComparison.Ordinal))
            {
                stripped = stripped[prefix.Length..].Trim();
            }
        }

        if (stripped.EndsWith(" province", StringComparison.Ordinal))
        {
            stripped = stripped[..^" province".Length].Trim();
        }
        else if (stripped.EndsWith(" city", StringComparison.Ordinal))
        {
            stripped = stripped[..^" city".Length].Trim();
        }

        return stripped.Replace("-", " ").Replace("  ", " ").Trim();
    }

    private static string RemoveDiacritics(string text)
    {
        var normalized = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            sb.Append(ch switch
            {
                'đ' => 'd',
                'Đ' => 'D',
                _ => ch
            });
        }

        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
