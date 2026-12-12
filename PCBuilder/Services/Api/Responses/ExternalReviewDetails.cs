using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using PCBuilder.Models;

namespace PCBuilder.Services;

public sealed partial class ExternalReviewsApi
{
    private readonly SemaphoreSlim[] detailGates = Enumerable.Range(0, 16)
        .Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    public async Task<ReviewInsights> GetInsightsAsync(string manufacturer, string model)
    {
        var rating = await GetAsync(manufacturer, model);
        var token = rating.PageToken;
        var key = configuration["SerpApi:ApiKey"]?.Trim();
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrEmpty(key))
            return new("noDetails");

        var cacheKey = "details:" + token;
        var gate = detailGates[(int)((uint)cacheKey.GetHashCode() % (uint)detailGates.Length)];
        await gate.WaitAsync();
        try
        {
            if (cache.TryGetValue<ReviewInsights>(cacheKey, out var saved) && saved != null)
                return saved;
            var result = await FetchInsightsAsync(token, key);
            cache.Set(cacheKey, result, result.Status == "unavailable"
                ? TimeSpan.FromMinutes(5) : TimeSpan.FromHours(6));
            return result;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<ReviewInsights> FetchInsightsAsync(string token, string key)
    {
        try
        {
            using var client = clients.CreateClient("SerpApi");
            var url = "https://serpapi.com/search.json?engine=google_immersive_product&gl=us&hl=en&page_token=" +
                Uri.EscapeDataString(Uri.UnescapeDataString(token)) + "&api_key=" + Uri.EscapeDataString(key);
            using var response = await client.GetAsync(url);
            if (!response.IsSuccessStatusCode) return new("unavailable");
            var root = await response.Content.ReadFromJsonAsync<JsonElement>();
            var product = Field(root, "product_results");
            if (product.ValueKind != JsonValueKind.Object || Text(root, "error") != null)
                return new("unavailable");
            return ParseInsights(product);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException
            or JsonException or IOException or NotSupportedException or UriFormatException)
        {
            return new("unavailable");
        }
    }

    private static JsonElement Field(JsonElement item, string name) =>
        item.ValueKind == JsonValueKind.Object && item.TryGetProperty(name, out var value) ? value : default;

    private static string? Text(JsonElement item, string name) =>
        Field(item, name) is { ValueKind: JsonValueKind.String } value &&
        value.GetString()?.Trim() is { Length: > 0 } text ? text : null;

    private static IEnumerable<JsonElement> Items(JsonElement array) =>
        array.ValueKind == JsonValueKind.Array ? array.EnumerateArray() : Enumerable.Empty<JsonElement>();

    private static string? Link(JsonElement item) =>
        Uri.TryCreate(Text(item, "link"), UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0 ? uri.AbsoluteUri : null;

    private static int[]? ReadCounts(JsonElement product)
    {
        var counts = new int[] { -1, -1, -1, -1, -1 };
        foreach (var row in Items(Field(product, "ratings")))
        {
            if (!int.TryParse(Field(row, "stars").ToString(), out var stars) || stars is < 1 or > 5 ||
                !int.TryParse(Field(row, "amount").ToString(), out var amount) || amount < 0 ||
                counts[stars - 1] != -1) return null;
            counts[stars - 1] = amount;
        }
        return counts.All(x => x >= 0) && counts.Any(x => x > 0) ? counts : null;
    }

    private static ReviewInsights ParseInsights(JsonElement product)
    {
        var counts = ReadCounts(product);
        var reviews = new List<ExternalReview>();
        foreach (var item in Items(Field(product, "user_reviews")))
        {
            var text = Text(item, "text");
            if (text == null || reviews.Any(x => x.Text == text)) continue;
            var value = Field(item, "rating");
            decimal? rating = value.ValueKind == JsonValueKind.Number &&
                value.TryGetDecimal(out var score) && score is >= 1 and <= 5 ? score : null;
            reviews.Add(new(text, Text(item, "source") ?? "Google Shopping",
                Text(item, "user_name"), rating, Link(item)));
            if (reviews.Count == 3) break;
        }

        var insights = Field(product, "top_insights");
        var groups = insights.ValueKind == JsonValueKind.Object ? new[] { insights } : Items(insights);
        ReviewPoint[] Points(string field) => groups
            .SelectMany(group => Items(Field(group, "items")))
            .SelectMany(item => Items(Field(item, field))
                .Where(x => x.ValueKind == JsonValueKind.String)
                .Select(x => new ReviewPoint(x.GetString()!.Trim(),
                    Text(item, "source") ?? "Google Shopping", Link(item))))
            .Where(x => x.Text.Length > 0)
            .DistinctBy(x => x.Text, StringComparer.OrdinalIgnoreCase).Take(3).ToArray();

        var pros = Points("pros");
        var cons = Points("cons");
        return counts == null && reviews.Count + pros.Length + cons.Length == 0
            ? new("noDetails") : new("ok", counts, reviews.ToArray(), pros, cons);
    }
}
