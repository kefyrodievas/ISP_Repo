using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;
using PCBuilder.Models;

namespace PCBuilder.Services;

public sealed partial class ExternalReviewsApi(
    IHttpClientFactory clients, IConfiguration configuration, IMemoryCache cache)
{
    private readonly SemaphoreSlim[] gates = Enumerable.Range(0, 32)
        .Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    private sealed record SearchResponse(
        [property: JsonPropertyName("shopping_results")] List<Offer?>? Results,
        string? Error);

    private sealed record Offer(string? Title, string? Source, decimal? Rating, int? Reviews,
        [property: JsonPropertyName("immersive_product_page_token")] string? PageToken);

    private static string Normalize(string value) =>
        Regex.Replace(value.ToUpperInvariant(), "[^A-Z0-9]+", " ").Trim();

    private static bool Matches(string? title, string brand, string model)
    {
        if (string.IsNullOrWhiteSpace(title)) return false;
        var name = " " + Normalize(title) + " ";
        if (!name.Contains(" " + brand + " ") || !name.Contains(" " + model + " ")) return false;
        if (Regex.IsMatch(name, @"\b(BUNDLE|COMBO|PREBUILT|LAPTOP|NOTEBOOK|WORKSTATION|GAMING PC|DESKTOP PC|GAMING COMPUTER|COMPATIBLE WITH)\b"))
            return false;
        return !model.StartsWith("RYZEN ") ||
            !Regex.IsMatch(name, @"\b(RTX|GTX|RADEON|SSD|MOTHERBOARD|COOLER|RAM|DDR[45])\b");
    }

    public async Task<ExternalRating> GetAsync(string manufacturer, string modelName)
    {
        var key = configuration["SerpApi:ApiKey"]?.Trim();
        if (string.IsNullOrEmpty(key)) return new("missingKey");
        var brand = Normalize(manufacturer);
        var model = Normalize(modelName);
        if (brand.Length == 0 || !model.Any(char.IsDigit)) return new("noMatch");

        var cacheKey = "serpapi:" + brand + ":" + model;
        var gate = gates[(int)((uint)cacheKey.GetHashCode() % (uint)gates.Length)];
        await gate.WaitAsync();
        try
        {
            if (cache.TryGetValue<ExternalRating>(cacheKey, out var saved) && saved != null)
                return saved;
            var result = await FetchAsync(manufacturer + " " + modelName, brand, model, key);
            var duration = result.Status switch
            {
                "ok" => TimeSpan.FromHours(6),
                "noMatch" => TimeSpan.FromMinutes(30),
                _ => TimeSpan.FromMinutes(1)
            };
            cache.Set(cacheKey, result, duration);
            return result;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<ExternalRating> FetchAsync(string query, string brand, string model, string key)
    {
        try
        {
            using var client = clients.CreateClient("SerpApi");
            var url = "https://serpapi.com/search.json?engine=google_shopping&gl=us&hl=en&q=" +
                Uri.EscapeDataString(query) + "&api_key=" + Uri.EscapeDataString(key);
            using var response = await client.GetAsync(url);
            if (!response.IsSuccessStatusCode) return new("unavailable");
            var data = await response.Content.ReadFromJsonAsync<SearchResponse>();
            if (data is null || !string.IsNullOrEmpty(data.Error)) return new("unavailable");

            var best = data.Results?.OfType<Offer>()
                .Where(x => x.Rating is >= 1 and <= 5 && x.Reviews is > 0 &&
                    Matches(x.Title, brand, model))
                .OrderByDescending(x => x.Reviews)
                .ThenByDescending(x => !string.IsNullOrWhiteSpace(x.PageToken))
                .FirstOrDefault();

            return best is null ? new("noMatch") :
                new("ok", best.Rating!.Value, best.Reviews!.Value, best.Title, best.Source, best.PageToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException
            or JsonException or IOException or NotSupportedException)
        {
            return new("unavailable");
        }
    }
}
