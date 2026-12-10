using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TruckLink.Helpers;
using TruckLink.Services.Interfaces;

namespace TruckLink.Controllers;

/// <summary>
/// Proxy nội bộ cho tìm kiếm địa điểm, định tuyến OSRM và ước tính giá cước công ty.
/// Ưu tiên ArcGIS World Geocoding (hoạt động ổn định tại VN), dự phòng Nominatim (OpenStreetMap).
/// </summary>
[Authorize]
[Route("[controller]/[action]")]
public class MapController : Controller
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IPricingService _pricingService;
    private readonly ILogger<MapController> _logger;

    public MapController(
        IHttpClientFactory httpClientFactory,
        IPricingService pricingService,
        ILogger<MapController> logger)
    {
        _httpClientFactory = httpClientFactory;
        _pricingService = pricingService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Search(string? q, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2)
        {
            return Ok(new { ok = true, items = Array.Empty<object>() });
        }

        var query = q.Trim();

        // 1. Ưu tiên ArcGIS World Geocoding (chặn ít hơn tại VN, hỗ trợ tìm tiếng Việt tốt)
        var arcGisItems = await TrySearchArcGisAsync(query, ct);
        if (arcGisItems != null)
        {
            return Ok(new { ok = true, items = arcGisItems });
        }

        // 2. Dự phòng Nominatim (OpenStreetMap)
        var nominatimItems = await TrySearchNominatimAsync(query, ct);
        if (nominatimItems != null)
        {
            return Ok(new { ok = true, items = nominatimItems });
        }

        return Ok(new
        {
            ok = false,
            items = Array.Empty<object>(),
            message = "Không thể kết nối dịch vụ tìm kiếm địa điểm. Bạn vẫn có thể bấm trực tiếp trên bản đồ để ghim."
        });
    }

    [HttpGet]
    public async Task<IActionResult> Reverse(double lat, double lng, CancellationToken ct)
    {
        if (double.IsNaN(lat) || double.IsInfinity(lat) || lat < -90 || lat > 90 ||
            double.IsNaN(lng) || double.IsInfinity(lng) || lng < -180 || lng > 180)
        {
            return BadRequest(new { ok = false, message = "Tọa độ không hợp lệ." });
        }

        // 1. Ưu tiên ArcGIS reverseGeocode
        var arcGisResult = await TryReverseArcGisAsync(lat, lng, ct);
        if (arcGisResult != null)
        {
            return Ok(new
            {
                ok = true,
                displayName = arcGisResult.Value.DisplayName,
                shortAddress = arcGisResult.Value.ShortAddress,
                province = arcGisResult.Value.Province
            });
        }

        // 2. Dự phòng Nominatim reverse
        var nominatimResult = await TryReverseNominatimAsync(lat, lng, ct);
        if (nominatimResult != null)
        {
            return Ok(new
            {
                ok = true,
                displayName = nominatimResult.Value.DisplayName,
                shortAddress = nominatimResult.Value.ShortAddress,
                province = nominatimResult.Value.Province
            });
        }

        return Ok(new
        {
            ok = false,
            message = "Đã ghim tọa độ. Không thể tự động điền tên đường, vui lòng kiểm tra lại ô địa chỉ."
        });
    }

    [HttpGet]
    public async Task<IActionResult> Route(double fromLat, double fromLng, double toLat, double toLng, CancellationToken ct)
    {
        if (!IsValidCoord(fromLat, fromLng) || !IsValidCoord(toLat, toLng))
        {
            return BadRequest(new { ok = false, message = "Tọa độ lộ trình không hợp lệ." });
        }

        var path = string.Create(
            CultureInfo.InvariantCulture,
            $"route/v1/driving/{fromLng:0.######},{fromLat:0.######};{toLng:0.######},{toLat:0.######}?overview=simplified&geometries=geojson");

        var route = await TryGetOsrmRouteAsync("OsrmPrimary", path, ct)
                    ?? await TryGetOsrmRouteAsync("OsrmFallback", path, ct);

        if (route != null)
        {
            return Ok(new
            {
                ok = true,
                isRoadRoute = true,
                distanceKm = route.Value.DistanceKm,
                durationMinutes = route.Value.DurationMinutes,
                durationText = MapHelper.FormatDuration(route.Value.DurationMinutes),
                coordinates = route.Value.Coordinates
            });
        }

        var fallbackKm = MapHelper.CalculateDistanceKm((decimal)fromLat, (decimal)fromLng, (decimal)toLat, (decimal)toLng) ?? 0;
        return Ok(new
        {
            ok = true,
            isRoadRoute = false,
            distanceKm = fallbackKm,
            durationMinutes = (int?)null,
            durationText = string.Empty,
            coordinates = new[] { new[] { fromLat, fromLng }, new[] { toLat, toLng } }
        });
    }

    [HttpGet]
    public async Task<IActionResult> EstimatePrice(
        int vehicleTypeId,
        int? bodyTypeId,
        decimal minPayloadTons,
        decimal? distanceKm,
        CancellationToken ct)
    {
        if (vehicleTypeId <= 0 || minPayloadTons <= 0)
        {
            return Ok(new { ok = false, hasRule = false });
        }

        var result = await _pricingService.EstimatePriceAsync(vehicleTypeId, bodyTypeId, minPayloadTons, distanceKm, ct);
        return Ok(new
        {
            ok = true,
            hasRule = result.HasRule,
            estimatedPrice = result.EstimatedPrice,
            ruleName = result.RuleName,
            baseFare = result.BaseFare,
            pricePerKm = result.PricePerKm,
            surchargePercent = result.SurchargePercent
        });
    }

    private static bool IsValidCoord(double lat, double lng)
    {
        return !double.IsNaN(lat) && !double.IsInfinity(lat) && lat >= -90 && lat <= 90 &&
               !double.IsNaN(lng) && !double.IsInfinity(lng) && lng >= -180 && lng <= 180;
    }

    private async Task<(double DistanceKm, int DurationMinutes, List<double[]> Coordinates)?> TryGetOsrmRouteAsync(
        string clientName,
        string path,
        CancellationToken ct)
    {
        try
        {
            var client = _httpClientFactory.CreateClient(clientName);
            using var response = await client.GetAsync(path, ct);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = doc.RootElement;

            if (!string.Equals(GetStringProp(root, "code"), "Ok", StringComparison.OrdinalIgnoreCase) ||
                !root.TryGetProperty("routes", out var routes) ||
                routes.ValueKind != JsonValueKind.Array ||
                routes.GetArrayLength() == 0)
            {
                return null;
            }

            var firstRoute = routes[0];
            if (!TryParseDouble(firstRoute, "distance", out var distanceMeters) ||
                !TryParseDouble(firstRoute, "duration", out var durationSeconds))
            {
                return null;
            }

            var coords = new List<double[]>();
            if (firstRoute.TryGetProperty("geometry", out var geometry) &&
                geometry.TryGetProperty("coordinates", out var rawCoords) &&
                rawCoords.ValueKind == JsonValueKind.Array)
            {
                foreach (var pt in rawCoords.EnumerateArray())
                {
                    if (pt.ValueKind == JsonValueKind.Array && pt.GetArrayLength() >= 2 &&
                        pt[0].TryGetDouble(out var lng) && pt[1].TryGetDouble(out var lat))
                    {
                        coords.Add(new[] { lat, lng });
                    }
                }
            }

            if (coords.Count < 2)
            {
                return null;
            }

            var km = Math.Round(distanceMeters / 1000.0, 1, MidpointRounding.AwayFromZero);
            var mins = (int)Math.Max(1, Math.Ceiling(durationSeconds / 60.0));
            return (km, mins, coords);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "Lỗi khi gọi OSRM routing ({Client}).", clientName);
            return null;
        }
    }

    private async Task<List<object>?> TrySearchArcGisAsync(string query, CancellationToken ct)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("ArcGisGeocode");
            var url = "findAddressCandidates" +
                      $"?SingleLine={Uri.EscapeDataString(query)}" +
                      "&countryCode=VNM" +
                      "&outFields=Match_addr,LongLabel,ShortLabel,Region,Subregion,City,District,PlaceName,StAddr" +
                      "&maxLocations=5&f=pjson";

            using var response = await client.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) || candidates.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var items = new List<object>();
            foreach (var cand in candidates.EnumerateArray())
            {
                if (!cand.TryGetProperty("location", out var loc) ||
                    !TryParseDouble(loc, "y", out var lat) ||
                    !TryParseDouble(loc, "x", out var lng))
                {
                    continue;
                }

                var fallbackAddress = GetStringProp(cand, "address") ?? string.Empty;
                var attrs = cand.TryGetProperty("attributes", out var a) && a.ValueKind == JsonValueKind.Object ? a : default;

                var matchAddr = attrs.ValueKind == JsonValueKind.Object
                    ? (GetStringProp(attrs, "Match_addr") ?? fallbackAddress)
                    : fallbackAddress;

                var province = ExtractArcGisProvince(attrs, matchAddr);
                var shortAddress = ExtractArcGisShortAddress(attrs, matchAddr, province);

                items.Add(new
                {
                    lat,
                    lng,
                    displayName = matchAddr,
                    shortAddress,
                    province
                });
            }

            return items;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "Lỗi khi tìm kiếm địa chỉ ArcGIS Geocoding.");
            return null;
        }
    }

    private async Task<(string DisplayName, string ShortAddress, string? Province)?> TryReverseArcGisAsync(double lat, double lng, CancellationToken ct)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("ArcGisGeocode");
            var latStr = lat.ToString("0.######", CultureInfo.InvariantCulture);
            var lngStr = lng.ToString("0.######", CultureInfo.InvariantCulture);
            var url = $"reverseGeocode?location={lngStr},{latStr}&langCode=vi&f=pjson";

            using var response = await client.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            if (!doc.RootElement.TryGetProperty("address", out var addr) || addr.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var matchAddr = GetStringProp(addr, "Match_addr") ?? GetStringProp(addr, "LongLabel") ?? string.Empty;
            var province = ExtractArcGisProvince(addr, matchAddr);

            var street = GetStringProp(addr, "Address") ?? GetStringProp(addr, "ShortLabel");
            var neighborhood = GetStringProp(addr, "Neighborhood");
            var district = GetStringProp(addr, "District") ?? GetStringProp(addr, "Subregion");

            var parts = new[] { street, neighborhood, district }
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var shortAddress = parts.Count > 0
                ? string.Join(", ", parts)
                : ExtractArcGisShortAddress(addr, matchAddr, province);

            if (shortAddress.Length > 280)
            {
                shortAddress = shortAddress[..280];
            }

            return (matchAddr, shortAddress, province);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "Lỗi khi reverse geocoding ArcGIS.");
            return null;
        }
    }

    private async Task<List<object>?> TrySearchNominatimAsync(string query, CancellationToken ct)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("Nominatim");
            var url = $"search?format=jsonv2&countrycodes=vn&addressdetails=1&limit=5&q={Uri.EscapeDataString(query)}";
            using var response = await client.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var items = new List<object>();
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                if (!TryParseDouble(el, "lat", out var lat) || !TryParseDouble(el, "lon", out var lng))
                {
                    continue;
                }

                var displayName = el.TryGetProperty("display_name", out var dn) ? dn.GetString() ?? string.Empty : string.Empty;
                var (province, shortAddress) = ExtractNominatimParts(el, displayName);
                items.Add(new
                {
                    lat,
                    lng,
                    displayName,
                    shortAddress,
                    province
                });
            }

            return items;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "Lỗi khi tìm kiếm địa chỉ Nominatim.");
            return null;
        }
    }

    private async Task<(string DisplayName, string ShortAddress, string? Province)?> TryReverseNominatimAsync(double lat, double lng, CancellationToken ct)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("Nominatim");
            var latStr = lat.ToString("0.######", CultureInfo.InvariantCulture);
            var lngStr = lng.ToString("0.######", CultureInfo.InvariantCulture);
            var url = $"reverse?format=jsonv2&addressdetails=1&zoom=18&lat={latStr}&lon={lngStr}";

            using var response = await client.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = doc.RootElement;
            var displayName = root.TryGetProperty("display_name", out var dn) ? dn.GetString() ?? string.Empty : string.Empty;
            var (province, shortAddress) = ExtractNominatimParts(root, displayName);
            return (displayName, shortAddress, province);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "Lỗi khi reverse geocoding Nominatim.");
            return null;
        }
    }

    private static string? ExtractArcGisProvince(JsonElement obj, string matchAddr)
    {
        if (obj.ValueKind == JsonValueKind.Object)
        {
            foreach (var key in new[] { "Region", "City", "Subregion" })
            {
                var matched = MapHelper.MatchVietnamProvince(GetStringProp(obj, key));
                if (!string.IsNullOrWhiteSpace(matched))
                {
                    return matched;
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(matchAddr))
        {
            var segments = matchAddr.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            for (var i = segments.Length - 1; i >= 0; i--)
            {
                var matched = MapHelper.MatchVietnamProvince(segments[i]);
                if (!string.IsNullOrWhiteSpace(matched))
                {
                    return matched;
                }
            }
        }

        return null;
    }

    private static string ExtractArcGisShortAddress(JsonElement attrs, string matchAddr, string? province)
    {
        if (attrs.ValueKind == JsonValueKind.Object)
        {
            var stAddr = GetStringProp(attrs, "StAddr");
            var placeName = GetStringProp(attrs, "PlaceName");
            var district = GetStringProp(attrs, "District");
            var city = GetStringProp(attrs, "City");

            var parts = new[] { stAddr, placeName, district, city }
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (parts.Count > 0)
            {
                return string.Join(", ", parts);
            }
        }

        var shortText = matchAddr;
        if (shortText.Length > 280)
        {
            shortText = shortText[..280];
        }
        return shortText;
    }

    private static bool TryParseDouble(JsonElement el, string prop, out double value)
    {
        value = 0;
        if (!el.TryGetProperty(prop, out var raw))
        {
            return false;
        }

        return raw.ValueKind switch
        {
            JsonValueKind.Number => raw.TryGetDouble(out value),
            JsonValueKind.String => double.TryParse(raw.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out value),
            _ => false
        };
    }

    private static (string? Province, string ShortAddress) ExtractNominatimParts(JsonElement root, string fallbackDisplayName)
    {
        string? province = null;
        var addressParts = new List<string>();

        if (root.TryGetProperty("address", out var addr) && addr.ValueKind == JsonValueKind.Object)
        {
            foreach (var candidateKey in new[] { "city", "state", "province", "county" })
            {
                if (addr.TryGetProperty(candidateKey, out var propVal) && propVal.ValueKind == JsonValueKind.String)
                {
                    province = MapHelper.MatchVietnamProvince(propVal.GetString());
                    if (!string.IsNullOrWhiteSpace(province))
                    {
                        break;
                    }
                }
            }

            var house = GetStringProp(addr, "house_number");
            var road = GetStringProp(addr, "road") ?? GetStringProp(addr, "pedestrian") ?? GetStringProp(addr, "industrial");
            var amenity = GetStringProp(addr, "amenity") ?? GetStringProp(addr, "building") ?? GetStringProp(addr, "commercial");
            var streetPart = string.Join(" ", new[] { house, road }.Where(x => !string.IsNullOrWhiteSpace(x)));
            if (!string.IsNullOrWhiteSpace(amenity) && string.IsNullOrWhiteSpace(streetPart))
            {
                streetPart = amenity;
            }
            if (!string.IsNullOrWhiteSpace(streetPart))
            {
                addressParts.Add(streetPart);
            }

            var ward = GetStringProp(addr, "quarter") ?? GetStringProp(addr, "suburb") ?? GetStringProp(addr, "neighbourhood") ?? GetStringProp(addr, "village");
            if (!string.IsNullOrWhiteSpace(ward))
            {
                addressParts.Add(ward);
            }

            var district = GetStringProp(addr, "city_district") ?? GetStringProp(addr, "district") ?? GetStringProp(addr, "town");
            if (!string.IsNullOrWhiteSpace(district) && !string.Equals(district, province, StringComparison.OrdinalIgnoreCase))
            {
                addressParts.Add(district);
            }
        }

        var shortAddress = addressParts.Count > 0
            ? string.Join(", ", addressParts.Distinct(StringComparer.OrdinalIgnoreCase))
            : TrimFallbackDisplayName(fallbackDisplayName);

        if (shortAddress.Length > 280)
        {
            shortAddress = shortAddress[..280];
        }

        return (province, shortAddress);
    }

    private static string? GetStringProp(JsonElement obj, string key)
    {
        return obj.TryGetProperty(key, out var val) && val.ValueKind == JsonValueKind.String
            ? val.GetString()?.Trim()
            : null;
    }

    private static string TrimFallbackDisplayName(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return string.Empty;
        }

        var segments = displayName.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => !s.Equals("Việt Nam", StringComparison.OrdinalIgnoreCase) && !s.Equals("Vietnam", StringComparison.OrdinalIgnoreCase))
            .Take(3);
        return string.Join(", ", segments);
    }
}
