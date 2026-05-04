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

    // Validátor real Twitter handle (NE tweet/intent/i/trending links).
    private static readonly System.Text.RegularExpressions.Regex TwitterHandleRegex = new(
        @"^https?://(www\.)?(twitter\.com|x\.com)/(?!i/|intent/|search\?)[A-Za-z0-9_]{1,15}/?(\?.*)?$",
        System.Text.RegularExpressions.RegexOptions.Compiled | System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    // Telegram handle nebo group/channel.
    private static readonly System.Text.RegularExpressions.Regex TelegramHandleRegex = new(
        @"^https?://(www\.)?t\.me/[A-Za-z0-9_+]+/?$",
        System.Text.RegularExpressions.RegexOptions.Compiled | System.Text.RegularExpressions.RegexOptions.IgnoreCase);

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
                info.TwitterUrl = ExtractValidatedSocial(infoEl, "twitter", TwitterHandleRegex);
                info.TelegramUrl = ExtractValidatedSocial(infoEl, "telegram", TelegramHandleRegex);
                info.WebsiteUrl = ExtractValidatedWebsite(infoEl);
            }

            if (pair.TryGetProperty("labels", out var labelsEl) && labelsEl.ValueKind == JsonValueKind.Array)
            {
                info.Labels = string.Join(",", labelsEl.EnumerateArray().Select(l => l.GetString() ?? "").Where(s => !string.IsNullOrEmpty(s)));
            }

            // Volume 24h
            if (pair.TryGetProperty("volume", out var volEl) && volEl.TryGetProperty("h24", out var v24)
                && v24.ValueKind == JsonValueKind.Number)
            {
                info.Volume24hUsd = v24.GetDecimal();
            }

            // Liquidity USD
            if (pair.TryGetProperty("liquidity", out var liqEl) && liqEl.TryGetProperty("usd", out var liqUsd)
                && liqUsd.ValueKind == JsonValueKind.Number)
            {
                info.LiquidityUsd = liqUsd.GetDecimal();
            }

            // Market cap (FDV)
            if (pair.TryGetProperty("marketCap", out var mcEl) && mcEl.ValueKind == JsonValueKind.Number)
            {
                info.MarketCapUsd = mcEl.GetDecimal();
            }
            else if (pair.TryGetProperty("fdv", out var fdvEl) && fdvEl.ValueKind == JsonValueKind.Number)
            {
                info.MarketCapUsd = fdvEl.GetDecimal();
            }

            // Price change 24h
            if (pair.TryGetProperty("priceChange", out var pcEl) && pcEl.TryGetProperty("h24", out var pch24)
                && pch24.ValueKind == JsonValueKind.Number)
            {
                info.PriceChange24hPct = pch24.GetDecimal();
            }

            // Tx counts 24h (buys/sells)
            if (pair.TryGetProperty("txns", out var txEl) && txEl.TryGetProperty("h24", out var tx24))
            {
                if (tx24.TryGetProperty("buys", out var buys) && buys.ValueKind == JsonValueKind.Number)
                    info.Buys24h = buys.GetInt32();
                if (tx24.TryGetProperty("sells", out var sells) && sells.ValueKind == JsonValueKind.Number)
                    info.Sells24h = sells.GetInt32();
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

    private static string? ExtractValidatedSocial(JsonElement infoEl, string platform, System.Text.RegularExpressions.Regex validator)
    {
        if (!infoEl.TryGetProperty("socials", out var socials) || socials.ValueKind != JsonValueKind.Array)
            return null;
        foreach (var s in socials.EnumerateArray())
        {
            if (s.TryGetProperty("type", out var t) && t.ValueKind == JsonValueKind.String
                && string.Equals(t.GetString(), platform, StringComparison.OrdinalIgnoreCase)
                && s.TryGetProperty("url", out var u))
            {
                var url = u.GetString();
                if (!string.IsNullOrEmpty(url) && validator.IsMatch(url)) return url;
            }
        }
        return null;
    }

    private static string? ExtractValidatedWebsite(JsonElement infoEl)
    {
        if (!infoEl.TryGetProperty("websites", out var sites) || sites.ValueKind != JsonValueKind.Array
            || sites.GetArrayLength() == 0)
            return null;
        foreach (var site in sites.EnumerateArray())
        {
            if (!site.TryGetProperty("url", out var u)) continue;
            var url = u.GetString();
            if (string.IsNullOrEmpty(url)) continue;
            // Reject Twitter/X URLs (mistakenly listed as "website") — i.e. trending pages.
            var lower = url.ToLowerInvariant();
            if (lower.Contains("twitter.com") || lower.Contains("x.com") || lower.Contains("t.me")) continue;
            // Real website OK.
            return url;
        }
        return null;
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
    public decimal? LiquidityUsd { get; set; }
    public decimal? MarketCapUsd { get; set; }
    public decimal? PriceChange24hPct { get; set; }
    public int Buys24h { get; set; }
    public int Sells24h { get; set; }
}
