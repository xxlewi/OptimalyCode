using AutoMapper;
using OptimalyTrading.Domain.DTOs;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockScreenService : IScreenService
{
    private static readonly Dictionary<int, ScreenConfigDto> _configs;
    private static int _nextId;

    private readonly IMapper _mapper;

    public MockScreenService(IMapper mapper)
    {
        _mapper = mapper;
    }

    static MockScreenService()
    {
        var initial = new[]
        {
            new ScreenConfigDto
            {
                Id = 1,
                ScreenName = "Conservative FA",
                SelectedScreenType = ScreenType.FallenAngel,
                Frequency = "Denne",
                IsActive = true,
                MinDropPercent = 50,
                MaxDropPercent = 80,
                MinStabilizationDays = 20,
                AtrTrend = "klesajici",
                RequireRsiDivergence = true,
                VolumeTrend = "rostouci",
                MaxDebtEquity = "prumer",
                RevenueTrend = "rostouci-nebo-stabilni",
                FreeCashFlow = "pozitivni",
                MinMarketCap = "1B",
                WatchlistType = "sp500",
                AlertDashboard = true,
                AlertTelegram = false,
                AlertEmail = false
            },
            new ScreenConfigDto
            {
                Id = 2,
                ScreenName = "Major Pairs Trend",
                SelectedScreenType = ScreenType.ForexTrend,
                Frequency = "Denne",
                IsActive = true,
                MinAdx = 25,
                EmaConfirmation = 200,
                RequireMacd = true,
                RequireD1Bias = true,
                RequireH4Confirmation = true,
                RequireH1Entry = true,
                RequireSentimentAlignment = true,
                MinSentimentConfidence = 60,
                WatchlistType = "major_forex",
                AlertDashboard = true,
                AlertTelegram = false,
                AlertEmail = false
            },
            new ScreenConfigDto
            {
                Id = 3,
                ScreenName = "Monthly Rotation",
                SelectedScreenType = ScreenType.SectorRotation,
                Frequency = "Denne",
                IsActive = true,
                RankingPeriod = "1M",
                TopSectorsLong = 3,
                BottomSectorsShort = 3,
                RebalanceTrigger = "zmena-poradi",
                RequireVolumeConfirmation = true,
                WatchlistType = "sp500",
                AlertDashboard = true,
                AlertTelegram = false,
                AlertEmail = false
            }
        };

        _configs = initial.ToDictionary(c => c.Id);
        _nextId = 4;
    }

    public Task<List<ScreenConfig>> GetConfigsAsync(CancellationToken ct = default)
    {
        return Task.FromResult(_mapper.Map<List<ScreenConfig>>(_configs.Values.ToList()));
    }

    public Task SaveConfigAsync(ScreenConfig config, CancellationToken ct = default)
    {
        var dto = _mapper.Map<ScreenConfigDto>(config);
        ScreenConfigDto saved;
        if (dto.Id == 0)
        {
            var newId = _nextId++;
            saved = dto with { Id = newId };
        }
        else
        {
            saved = dto;
        }

        _configs[saved.Id] = saved;
        return Task.CompletedTask;
    }

    public Task<List<ScreenResult>> RunScreenAsync(int screenConfigId, CancellationToken ct = default)
    {
        return Task.FromResult(new List<ScreenResult>());
    }

    public Task<List<ScreenTabDto>> GetUserScreensAsync(CancellationToken ct = default)
    {
        var tabs = new List<ScreenTabDto>
        {
            new ScreenTabDto(1, "Fallen Angel", 3),
            new ScreenTabDto(2, "Forex Trend", 2)
        };
        return Task.FromResult(tabs);
    }

    public Task<ScreenDetailDto> GetScreenDetailAsync(int screenId, CancellationToken ct = default)
    {
        var detail = screenId switch
        {
            1 => new ScreenDetailDto(
                1,
                "Fallen Angel",
                ScreenType.FallenAngel,
                "Hledá kvalitní akcie s prudkým poklesem od maxim, které vykazují stabilizaci a dobré fundamenty"
            ),
            2 => new ScreenDetailDto(
                2,
                "Forex Trend",
                ScreenType.ForexTrend,
                "Identifikuje silné trendy na forexových párech pomocí multi-timeframe analýzy"
            ),
            _ => new ScreenDetailDto(0, "", ScreenType.FallenAngel, "")
        };
        return Task.FromResult(detail);
    }

    public Task<List<ScreenHitDto>> GetActiveHitsAsync(int screenId, CancellationToken ct = default)
    {
        if (screenId == 1)
        {
            var now = DateTime.UtcNow;
            var hits = new List<ScreenHitDto>
            {
                new ScreenHitDto(
                    1,
                    "NFLX",
                    "Netflix Inc",
                    -62m,
                    true,
                    now.AddHours(-12),
                    new Dictionary<string, bool>
                    {
                        { "Stabilizace: 23 dní", true },
                        { "ATR trend: klesající", true },
                        { "RSI divergence: ANO", true },
                        { "Volume trend: rostoucí", true }
                    },
                    new Dictionary<string, string>
                    {
                        { "Debt/Equity", "0.8 (sekt. 1.2) ✓" },
                        { "Revenue", "+12% YoY ✓" },
                        { "Free Cash Flow", "+$1.2B ✓" },
                        { "EPS Growth", "+15% ✓" },
                        { "Důvod pádu", "Zpomalení růstu subscriber (dočasný)" }
                    },
                    5,
                    5
                ),
                new ScreenHitDto(
                    2,
                    "PYPL",
                    "PayPal Holdings",
                    -55m,
                    false,
                    now.AddDays(-3),
                    new Dictionary<string, bool>
                    {
                        { "Stabilizace: 18 dní", true },
                        { "ATR trend: klesající", true },
                        { "RSI divergence: ANO", true },
                        { "Volume trend: neutrální", false }
                    },
                    new Dictionary<string, string>
                    {
                        { "Debt/Equity", "0.6 (sekt. 1.2) ✓" },
                        { "Revenue", "+8% YoY ✓" },
                        { "Free Cash Flow", "+$0.9B ✓" },
                        { "EPS Growth", "+10% ✓" },
                        { "Důvod pádu", "Konkurenční tlak (Apple Pay)" }
                    },
                    4,
                    5
                ),
                new ScreenHitDto(
                    3,
                    "DIS",
                    "Walt Disney",
                    -48m,
                    false,
                    now.AddDays(-7),
                    new Dictionary<string, bool>
                    {
                        { "Stabilizace: 32 dní", true },
                        { "ATR trend: klesající", true },
                        { "RSI divergence: NE", false },
                        { "Volume trend: rostoucí", true }
                    },
                    new Dictionary<string, string>
                    {
                        { "Debt/Equity", "1.1 (sekt. 1.2) ✓" },
                        { "Revenue", "+5% YoY ✓" },
                        { "Free Cash Flow", "+$0.5B ✓" },
                        { "EPS Growth", "+7% ✓" },
                        { "Důvod pádu", "Streaming ztráty (přechodné)" }
                    },
                    4,
                    5
                )
            };
            return Task.FromResult(hits);
        }
        else if (screenId == 2)
        {
            var now = DateTime.UtcNow;
            var hits = new List<ScreenHitDto>
            {
                new ScreenHitDto(
                    4,
                    "EUR/USD",
                    "Euro/Dollar",
                    0m,
                    false,
                    now.AddDays(-1),
                    new Dictionary<string, bool>
                    {
                        { "D1: ADX 32", true },
                        { "D1: Nad 200EMA", true },
                        { "D1: MACD bullish", true },
                        { "H4: RSI 58", true },
                        { "H4: BB střed", true },
                        { "H1: Pin bar setup", true }
                    },
                    new Dictionary<string, string>
                    {
                        { "Direction", "LONG" },
                        { "Confidence", "72%" },
                        { "Sentiment", "+0.3 (souhlasí)" }
                    },
                    3,
                    3
                ),
                new ScreenHitDto(
                    5,
                    "GBP/JPY",
                    "Pound/Yen",
                    0m,
                    false,
                    now.AddDays(-2),
                    new Dictionary<string, bool>
                    {
                        { "D1: ADX 28", true },
                        { "D1: Pod 200EMA", true },
                        { "D1: MACD bearish", true },
                        { "H4: RSI 42", true },
                        { "H4: BB dolní pásmo", true },
                        { "H1: Engulfing setup", true }
                    },
                    new Dictionary<string, string>
                    {
                        { "Direction", "SHORT" },
                        { "Confidence", "68%" },
                        { "Sentiment", "-0.2 (souhlasí)" }
                    },
                    3,
                    3
                )
            };
            return Task.FromResult(hits);
        }

        return Task.FromResult(new List<ScreenHitDto>());
    }

    public Task<ScreenStatsDto> GetStatsAsync(int screenId, CancellationToken ct = default)
    {
        var stats = screenId switch
        {
            1 => new ScreenStatsDto(
                TotalHits: 7,
                HitRate: 57m,
                SuccessfulHits: 4,
                AvgReturn: 85m,
                BestReturn: 340m,
                BestTicker: "META"
            ),
            2 => new ScreenStatsDto(
                TotalHits: 12,
                HitRate: 67m,
                SuccessfulHits: 8,
                AvgReturn: 120m,
                BestReturn: 280m,
                BestTicker: "EUR/JPY"
            ),
            _ => new ScreenStatsDto(0, 0m, 0, 0m, 0m, "")
        };
        return Task.FromResult(stats);
    }

    public Task<List<ScreenHistoryDto>> GetHistoryAsync(int screenId, CancellationToken ct = default)
    {
        if (screenId == 1)
        {
            var history = new List<ScreenHistoryDto>
            {
                new ScreenHistoryDto(
                    new DateTime(2025, 12, 5),
                    "INTC",
                    22m,
                    18m,
                    -18m,
                    "OPEN",
                    2
                ),
                new ScreenHistoryDto(
                    new DateTime(2025, 10, 1),
                    "SNAP",
                    8m,
                    12m,
                    50m,
                    "SUCCESS",
                    4
                ),
                new ScreenHistoryDto(
                    new DateTime(2025, 8, 20),
                    "WISH",
                    4.50m,
                    2.70m,
                    -40m,
                    "FAILURE",
                    6
                ),
                new ScreenHistoryDto(
                    new DateTime(2025, 7, 8),
                    "BABA",
                    80m,
                    92m,
                    15m,
                    "OPEN",
                    7
                ),
                new ScreenHistoryDto(
                    new DateTime(2025, 5, 12),
                    "DIS",
                    85m,
                    112m,
                    32m,
                    "SUCCESS",
                    9
                ),
                new ScreenHistoryDto(
                    new DateTime(2025, 3, 3),
                    "PYPL",
                    62m,
                    95m,
                    53m,
                    "SUCCESS",
                    11
                ),
                new ScreenHistoryDto(
                    new DateTime(2025, 1, 15),
                    "META",
                    120m,
                    528m,
                    340m,
                    "SUCCESS",
                    14
                )
            };
            return Task.FromResult(history);
        }
        else if (screenId == 2)
        {
            var history = new List<ScreenHistoryDto>
            {
                new ScreenHistoryDto(new DateTime(2025, 12, 10), "EUR/AUD", 1.6250m, 1.6520m, 45m, "OPEN", 2),
                new ScreenHistoryDto(new DateTime(2025, 11, 20), "AUD/JPY", 96.50m, 98.80m, 60m, "OPEN", 3),
                new ScreenHistoryDto(new DateTime(2025, 10, 15), "USD/CHF", 0.8850m, 0.8650m, -70m, "FAILURE", 4),
                new ScreenHistoryDto(new DateTime(2025, 9, 10), "GBP/USD", 1.2850m, 1.3150m, 100m, "SUCCESS", 5),
                new ScreenHistoryDto(new DateTime(2025, 8, 25), "EUR/JPY", 162.50m, 170.80m, 280m, "SUCCESS", 6),
                new ScreenHistoryDto(new DateTime(2025, 7, 18), "USD/CAD", 1.3550m, 1.3280m, -80m, "FAILURE", 7),
                new ScreenHistoryDto(new DateTime(2025, 6, 12), "NZD/USD", 0.6120m, 0.6450m, 140m, "SUCCESS", 8),
                new ScreenHistoryDto(new DateTime(2025, 5, 8), "AUD/USD", 0.6550m, 0.6920m, 150m, "SUCCESS", 9),
                new ScreenHistoryDto(new DateTime(2025, 4, 20), "EUR/GBP", 0.8550m, 0.8420m, -60m, "FAILURE", 10),
                new ScreenHistoryDto(new DateTime(2025, 3, 15), "USD/JPY", 148.20m, 152.80m, 90m, "SUCCESS", 11),
                new ScreenHistoryDto(new DateTime(2025, 2, 5), "GBP/JPY", 185.50m, 192.30m, 120m, "SUCCESS", 12),
                new ScreenHistoryDto(new DateTime(2025, 1, 10), "EUR/USD", 1.0500m, 1.1200m, 180m, "SUCCESS", 13)
            };
            return Task.FromResult(history);
        }

        return Task.FromResult(new List<ScreenHistoryDto>());
    }

    public Task IgnoreHitAsync(int hitId, CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }
}
