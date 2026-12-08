using System.Text.RegularExpressions;

namespace TruckLink.Tests;

public static class TestAntiForgeryHelper
{
    private static readonly Regex TokenRegex = new(
        @"<input[^>]*name=""__RequestVerificationToken""[^>]*value=""([^""]+)""",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static async Task<string> ExtractTokenAsync(HttpClient client, string url)
    {
        var html = await client.GetStringAsync(url);
        var match = TokenRegex.Match(html);
        if (!match.Success)
        {
            throw new InvalidOperationException($"Không tìm thấy __RequestVerificationToken tại URL: {url}");
        }

        return match.Groups[1].Value;
    }

    public static async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client,
        string formPageUrl,
        string postUrl,
        Dictionary<string, string> fields)
    {
        var token = await ExtractTokenAsync(client, formPageUrl);
        var payload = new Dictionary<string, string>(fields)
        {
            ["__RequestVerificationToken"] = token
        };

        return await client.PostAsync(postUrl, new FormUrlEncodedContent(payload));
    }
}
