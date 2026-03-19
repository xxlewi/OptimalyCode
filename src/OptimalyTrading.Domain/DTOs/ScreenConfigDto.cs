#nullable enable

using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Domain.DTOs;

public record ScreenConfigDto
{
    public int Id { get; init; }
    public string ScreenName { get; init; } = string.Empty;
    public ScreenType SelectedScreenType { get; init; }
    public string Frequency { get; init; } = "Denne";
    public bool IsActive { get; init; } = true;

    // Fallen Angel parametry
    public int MinDropPercent { get; init; } = 50;
    public int MaxDropPercent { get; init; } = 80;
    public int MinStabilizationDays { get; init; } = 20;
    public string AtrTrend { get; init; } = "klesajici";
    public bool RequireRsiDivergence { get; init; } = true;
    public string VolumeTrend { get; init; } = "rostouci";
    public string MaxDebtEquity { get; init; } = "prumer";
    public string RevenueTrend { get; init; } = "rostouci-nebo-stabilni";
    public string FreeCashFlow { get; init; } = "pozitivni";
    public string MinMarketCap { get; init; } = "1B";

    // Forex Trend parametry
    public int MinAdx { get; init; } = 25;
    public int EmaConfirmation { get; init; } = 200;
    public bool RequireMacd { get; init; } = true;
    public bool RequireD1Bias { get; init; } = true;
    public bool RequireH4Confirmation { get; init; } = true;
    public bool RequireH1Entry { get; init; } = true;
    public bool RequireSentimentAlignment { get; init; } = true;
    public int MinSentimentConfidence { get; init; } = 60;

    // Sector Rotation parametry
    public string RankingPeriod { get; init; } = "1M";
    public int TopSectorsLong { get; init; } = 3;
    public int BottomSectorsShort { get; init; } = 3;
    public string RebalanceTrigger { get; init; } = "zmena-poradi";
    public bool RequireVolumeConfirmation { get; init; } = true;

    // Watchlist properties
    public string WatchlistType { get; init; } = "custom";
    public string CustomTickers { get; init; } = string.Empty;
    public int TickerCount { get; init; }

    // Alert properties
    public bool AlertDashboard { get; init; } = true;
    public bool AlertTelegram { get; init; }
    public string TelegramBotToken { get; init; } = string.Empty;
    public string TelegramChatId { get; init; } = string.Empty;
    public bool AlertEmail { get; init; }
    public string AlertEmailAddress { get; init; } = string.Empty;
    public string AlertRepeat { get; init; } = "ne";
    public bool QuietModeEnabled { get; init; }
}
