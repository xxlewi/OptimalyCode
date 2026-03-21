#nullable enable

using AutoMapper;
using DotVVM.Framework.Hosting;
using DotVVM.Framework.ViewModel;
using Microsoft.AspNetCore.Http;
using OptimalyTrading.Domain.DTOs;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;
using System.ComponentModel.DataAnnotations;

namespace OptimalyTrading.Web.ViewModels;

public class ScreenConfigViewModel : TradingMasterPageViewModel
{
    private readonly IScreenService _screenService;
    private readonly IMapper _mapper;

    [FromRoute("Id")]
    public int? ScreenId { get; set; }

    public string? ErrorMessage { get; set; }
    public string? SuccessMessage { get; set; }
    public string? ToastMessage { get; set; }
    public string? ToastType { get; set; }

    // Basic properties
    [Required(ErrorMessage = "Název screenu je povinný")]
    [StringLength(100, ErrorMessage = "Název nesmí být delší než 100 znaků")]
    public string ScreenName { get; set; } = string.Empty;
    public ScreenType SelectedScreenType { get; set; } = ScreenType.FallenAngel;
    public string Frequency { get; set; } = "Denne";
    public bool IsActive { get; set; } = true;

    // Fallen Angel parameters
    [Range(1, 100, ErrorMessage = "Min. pokles musí být mezi 1-100%")]
    public int MinDropPercent { get; set; } = 50;
    [Range(1, 100, ErrorMessage = "Max. pokles musí být mezi 1-100%")]
    public int MaxDropPercent { get; set; } = 80;
    [Range(1, 365, ErrorMessage = "Stabilizace musí být mezi 1-365 dny")]
    public int MinStabilizationDays { get; set; } = 20;
    public string AtrTrend { get; set; } = "klesajici";
    public bool RequireRsiDivergence { get; set; } = true;
    public string VolumeTrend { get; set; } = "rostouci";
    public string MaxDebtToEquity { get; set; } = "prumer";
    public string RevenueTrend { get; set; } = "rostouci-nebo-stabilni";
    public string FreeCashFlow { get; set; } = "pozitivni";
    public string MinMarketCap { get; set; } = "1B";

    // Forex Trend parameters
    [Range(1, 100, ErrorMessage = "ADX musí být mezi 1-100")]
    public int MinAdx { get; set; } = 25;
    public string EmaConfirmation { get; set; } = "200";
    public bool RequireMacd { get; set; } = true;
    public bool RequireD1Bias { get; set; } = true;
    public bool RequireH4Confirmation { get; set; } = true;
    public bool RequireH1Entry { get; set; } = true;
    public bool RequireSentimentAlignment { get; set; } = true;
    [Range(1, 100, ErrorMessage = "Confidence musí být mezi 1-100%")]
    public int MinConfidence { get; set; } = 60;

    // Sector Rotation parameters
    public string RankingPeriod { get; set; } = "1M";
    [Range(1, 20, ErrorMessage = "Počet sektorů musí být mezi 1-20")]
    public int TopSectorsLong { get; set; } = 3;
    [Range(1, 20, ErrorMessage = "Počet sektorů musí být mezi 1-20")]
    public int BottomSectorsShort { get; set; } = 3;
    public string RebalanceTrigger { get; set; } = "zmena-poradi";
    public bool RequireVolumeConfirmation { get; set; } = true;

    // ComboBox option lists
    public List<string> FrequencyOptions { get; set; } = new() { "Hodine", "Denne", "Tydenne" };
    public List<string> AtrTrendOptions { get; set; } = new() { "klesajici", "stabilni", "jakekoliv" };
    public List<string> VolumeTrendOptions { get; set; } = new() { "rostouci", "stabilni", "jakekoliv" };
    public List<string> MaxDebtToEquityOptions { get; set; } = new() { "prumer", "1.0", "1.5", "2.0", "bez_omezeni" };
    public List<string> RevenueTrendOptions { get; set; } = new() { "rostouci-nebo-stabilni", "rostouci", "jakekoliv" };
    public List<string> FreeCashFlowOptions { get; set; } = new() { "pozitivni", "jakekoliv" };
    public List<string> MinMarketCapOptions { get; set; } = new() { "100M", "500M", "1B", "10B" };
    public List<string> EmaConfirmationOptions { get; set; } = new() { "50", "100", "200" };
    public List<string> RankingPeriodOptions { get; set; } = new() { "1W", "2W", "1M", "3M" };
    public List<string> RebalanceTriggerOptions { get; set; } = new() { "zmena-poradi", "tydenne", "mesicne" };
    public List<string> RepeatAlertOptions { get; set; } = new() { "ne", "za_24h", "za_tyden" };

    // Watchlist properties
    public string WatchlistType { get; set; } = "custom";
    public string CustomTickers { get; set; } = string.Empty;
    public int TickerCount { get; set; } = 0;

    // Alert properties
    public bool AlertDashboard { get; set; } = true;
    public bool AlertTelegram { get; set; } = false;
    public string TelegramBotToken { get; set; } = string.Empty;
    public string TelegramChatId { get; set; } = string.Empty;
    public bool AlertEmail { get; set; } = false;
    public string AlertEmailAddress { get; set; } = string.Empty;
    public string AlertRepeat { get; set; } = "ne";
    public bool QuietModeEnabled { get; set; } = true;

    public ScreenConfigViewModel(IScreenService screenService, IMapper mapper)
    {
        _screenService = screenService;
        _mapper = mapper;
    }

    public override async Task PreRender()
    {
        await base.PreRender();

        // Načtení toast zprávy z session
        var session = Context.GetAspNetCoreContext().Session;
        ToastMessage = session.GetString("ToastMessage");
        ToastType = session.GetString("ToastType") ?? "info";
        // Smažeme toast ze session po načtení
        session.Remove("ToastMessage");
        session.Remove("ToastType");

        if (!Context.IsPostBack && ScreenId.HasValue && ScreenId > 0)
        {
            var configs = await _screenService.GetConfigsAsync();
            var config = configs.FirstOrDefault(c => c.Id == ScreenId.Value);

            if (config == null)
            {
                ErrorMessage = "Screen nebyl nalezen.";
            }
            else
            {
                var dto = _mapper.Map<ScreenConfigDto>(config);
                ScreenName = dto.ScreenName;
                SelectedScreenType = dto.SelectedScreenType;
                Frequency = dto.Frequency;
                IsActive = dto.IsActive;
                MinDropPercent = dto.MinDropPercent;
                MaxDropPercent = dto.MaxDropPercent;
                MinStabilizationDays = dto.MinStabilizationDays;
                AtrTrend = dto.AtrTrend;
                RequireRsiDivergence = dto.RequireRsiDivergence;
                VolumeTrend = dto.VolumeTrend;
                MaxDebtToEquity = dto.MaxDebtEquity;
                RevenueTrend = dto.RevenueTrend;
                FreeCashFlow = dto.FreeCashFlow;
                MinMarketCap = dto.MinMarketCap;
                MinAdx = dto.MinAdx;
                EmaConfirmation = dto.EmaConfirmation.ToString();
                RequireMacd = dto.RequireMacd;
                RequireD1Bias = dto.RequireD1Bias;
                RequireH4Confirmation = dto.RequireH4Confirmation;
                RequireH1Entry = dto.RequireH1Entry;
                RequireSentimentAlignment = dto.RequireSentimentAlignment;
                MinConfidence = dto.MinSentimentConfidence;
                RankingPeriod = dto.RankingPeriod;
                TopSectorsLong = dto.TopSectorsLong;
                BottomSectorsShort = dto.BottomSectorsShort;
                RebalanceTrigger = dto.RebalanceTrigger;
                RequireVolumeConfirmation = dto.RequireVolumeConfirmation;
                WatchlistType = dto.WatchlistType;
                CustomTickers = dto.CustomTickers;
                AlertDashboard = dto.AlertDashboard;
                AlertTelegram = dto.AlertTelegram;
                TelegramBotToken = dto.TelegramBotToken;
                TelegramChatId = dto.TelegramChatId;
                AlertEmail = dto.AlertEmail;
                AlertEmailAddress = dto.AlertEmailAddress;
                AlertRepeat = dto.AlertRepeat;
                QuietModeEnabled = dto.QuietModeEnabled;
            }
        }

        UpdateTickerCount();
    }

    public async Task Save()
    {
        ErrorMessage = null;

        if (string.IsNullOrWhiteSpace(ScreenName))
        {
            ErrorMessage = "Název screenu je povinný";
            return;
        }

        if (SelectedScreenType == ScreenType.FallenAngel && MinDropPercent >= MaxDropPercent)
        {
            ErrorMessage = "Min. pokles musí být menší než max. pokles";
            return;
        }

        if (AlertTelegram && (string.IsNullOrEmpty(TelegramBotToken) || string.IsNullOrEmpty(TelegramChatId)))
        {
            ErrorMessage = "Telegram vyžaduje Bot token a Chat ID";
            return;
        }

        if (AlertEmail && string.IsNullOrEmpty(AlertEmailAddress))
        {
            ErrorMessage = "Email vyžaduje adresu";
            return;
        }

        var dto = new ScreenConfigDto
        {
            Id = ScreenId ?? 0,
            ScreenName = ScreenName,
            SelectedScreenType = SelectedScreenType,
            Frequency = Frequency,
            IsActive = IsActive,
            MinDropPercent = MinDropPercent,
            MaxDropPercent = MaxDropPercent,
            MinStabilizationDays = MinStabilizationDays,
            AtrTrend = AtrTrend,
            RequireRsiDivergence = RequireRsiDivergence,
            VolumeTrend = VolumeTrend,
            MaxDebtEquity = MaxDebtToEquity,
            RevenueTrend = RevenueTrend,
            FreeCashFlow = FreeCashFlow,
            MinMarketCap = MinMarketCap,
            MinAdx = MinAdx,
            EmaConfirmation = int.TryParse(EmaConfirmation, out var ema) ? ema : 200,
            RequireMacd = RequireMacd,
            RequireD1Bias = RequireD1Bias,
            RequireH4Confirmation = RequireH4Confirmation,
            RequireH1Entry = RequireH1Entry,
            RequireSentimentAlignment = RequireSentimentAlignment,
            MinSentimentConfidence = MinConfidence,
            RankingPeriod = RankingPeriod,
            TopSectorsLong = TopSectorsLong,
            BottomSectorsShort = BottomSectorsShort,
            RebalanceTrigger = RebalanceTrigger,
            RequireVolumeConfirmation = RequireVolumeConfirmation,
            WatchlistType = WatchlistType,
            CustomTickers = CustomTickers,
            TickerCount = TickerCount,
            AlertDashboard = AlertDashboard,
            AlertTelegram = AlertTelegram,
            TelegramBotToken = TelegramBotToken,
            TelegramChatId = TelegramChatId,
            AlertEmail = AlertEmail,
            AlertEmailAddress = AlertEmailAddress,
            AlertRepeat = AlertRepeat,
            QuietModeEnabled = QuietModeEnabled,
        };

        var config = _mapper.Map<ScreenConfig>(dto);
        config.CreatedAt = DateTime.UtcNow;
        config.UpdatedAt = DateTime.UtcNow;

        await _screenService.SaveConfigAsync(config);

        var session = Context.GetAspNetCoreContext().Session;
        session.SetString("ToastMessage", "Screen úspěšně uložen");
        session.SetString("ToastType", "success");

        Context.RedirectToRoute("MyScreens");
    }

    public void SelectFallenAngel()
    {
        SelectedScreenType = ScreenType.FallenAngel;
        OnScreenTypeChanged();
    }

    public void SelectForexTrend()
    {
        SelectedScreenType = ScreenType.ForexTrend;
        OnScreenTypeChanged();
    }

    public void SelectSectorRotation()
    {
        SelectedScreenType = ScreenType.SectorRotation;
        OnScreenTypeChanged();
    }

    public void OnScreenTypeChanged()
    {
        switch (SelectedScreenType)
        {
            case ScreenType.FallenAngel:
                MinDropPercent = 50;
                MaxDropPercent = 80;
                MinStabilizationDays = 20;
                AtrTrend = "klesajici";
                RequireRsiDivergence = true;
                VolumeTrend = "rostouci";
                MaxDebtToEquity = "prumer";
                RevenueTrend = "rostouci-nebo-stabilni";
                FreeCashFlow = "pozitivni";
                MinMarketCap = "1B";
                break;

            case ScreenType.ForexTrend:
                MinAdx = 25;
                EmaConfirmation = "200";
                RequireMacd = true;
                RequireD1Bias = true;
                RequireH4Confirmation = true;
                RequireH1Entry = true;
                RequireSentimentAlignment = true;
                MinConfidence = 60;
                break;

            case ScreenType.SectorRotation:
                RankingPeriod = "1M";
                TopSectorsLong = 3;
                BottomSectorsShort = 3;
                RebalanceTrigger = "zmena-poradi";
                RequireVolumeConfirmation = true;
                break;
        }
    }

    public void UpdateTickerCount()
    {
        if (WatchlistType != "custom")
        {
            TickerCount = 0;
            return;
        }

        TickerCount = CustomTickers
            .Split(',')
            .Select(x => x.Trim())
            .Where(x => !string.IsNullOrEmpty(x))
            .Count();
    }

    public void OnAlertTelegramChanged()
    {
    }

    public void OnAlertEmailChanged()
    {
    }
}
