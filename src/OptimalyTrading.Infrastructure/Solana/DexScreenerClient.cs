using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// DexScreener API klient — token info + social links.
/// Free tier: 60 req/min na search/pairs, žádný API key.
/// Endpoint: https://api.dexscreener.com/latest/dex/tokens/{mint}
/// </summary>
public sealed class DexScreenerClient
{
    private const string BaseUrl = "https://api.dexscreener.com/latest/dex";

    private readonly HttpClient _http;
    private readonly ILogger<DexScreenerClient> _logger;

    public DexScreenerClient(HttpClient http, ILogger<DexScreenerClient> logger)
    {
        _http = http;
        _logger = logger;
        _http.BaseAddress ??= new Uri(BaseUrl);
        _http.Timeout = TimeSpan.FromSeconds(15);
    }

    public async Task<DexScreenerTokenInfo?> GetTokenInfoAsync(string mint, CancellationToken ct = default)
    {
        try
        {
            var url = $"{BaseUrl}/tokens/{mint}";
            var resp = await _http.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) return null;

            var json = await resp.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (!root.TryGetProperty("pairs", out var pairs) || pairs.ValueKind != JsonValueKind.Array || pairs.GetArrayLength() == 0)
                return null;

            // Take first pair (highest volume typically).
            var pair = pairs[0];
            var info = new DexScreenerTokenInfo();

            if (pair.TryGetProperty("info", out var infoEl))
            {
                info.TwitterUrl = ExtractSocial(infoEl, "twitter");
                info.TelegramUrl = ExtractSocial(infoEl, "telegram");
                info.WebsiteUrl = ExtractWebsite(infoEl);
            }

            if (pair.TryGetProperty("labels", out var labelsEl) && labelsEl.ValueKind == JsonValueKind.Array)
            {
                info.Labels = string.Join(",", labelsEl.EnumerateArray().Select(l => l.GetString() ?? "").Where(s => !string.IsNullOrEmpty(s)));
            }

            if (pair.TryGetProperty("volume", out var volEl) && volEl.TryGetProperty("h24", out var v24)
                && v24.ValueKind == JsonValueKind.Number)
            {
                info.Volume24hUsd = v24.GetDecimal();
            }

            info.HasPair = true;
            return info;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "DexScreener fetch failed pro {Mint}", mint);
            return null;
        }
    }

    private static string? ExtractSocial(JsonElement infoEl, string platform)
    {
        if (!infoEl.TryGetProperty("socials", out var socials) || socials.ValueKind != JsonValueKind.Array)
            return null;
        foreach (var s in socials.EnumerateArray())
        {
            if (s.TryGetProperty("type", out var t) && t.ValueKind == JsonValueKind.String
                && string.Equals(t.GetString(), platform, StringComparison.OrdinalIgnoreCase)
                && s.TryGetProperty("url", out var u))
                return u.GetString();
        }
        return null;
    }

    private static string? ExtractWebsite(JsonElement infoEl)
    {
        if (!infoEl.TryGetProperty("websites", out var sites) || sites.ValueKind != JsonValueKind.Array
            || sites.GetArrayLength() == 0)
            return null;
        var first = sites[0];
        return first.TryGetProperty("url", out var u) ? u.GetString() : null;
    }
}

public sealed class DexScreenerTokenInfo
{
    public bool HasPair { get; set; }
    public string? TwitterUrl { get; set; }
    public string? TelegramUrl { get; set; }
    public string? WebsiteUrl { get; set; }
    public string? Labels { get; set; }
    public decimal? Volume24hUsd { get; set; }
}
