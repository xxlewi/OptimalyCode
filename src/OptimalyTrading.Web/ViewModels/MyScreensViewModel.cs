#nullable enable

using DotVVM.Framework.Hosting;
using DotVVM.Framework.ViewModel;
using Microsoft.AspNetCore.Http;
using OptimalyTrading.Domain.DTOs;
using OptimalyTrading.Domain.Interfaces;

namespace OptimalyTrading.Web.ViewModels;

public class MyScreensViewModel : TradingMasterPageViewModel
{
    private readonly IScreenService _screenService;
    private readonly IFundamentalService _fundamentalService;

    public string? SuccessMessage { get; set; }
    public List<ScreenTabDto> ScreenTabs { get; set; } = new();
    public int ActiveScreenId { get; set; }
    public ScreenDetailDto? ActiveScreen { get; set; }
    public List<ScreenHitViewModel> ActiveHits { get; set; } = new();
    public ScreenStatsDto Stats { get; set; } = new ScreenStatsDto(0, 0, 0, 0, 0, "");
    public List<ScreenHistoryViewModel> History { get; set; } = new();
    public bool IsHistoryExpanded { get; set; }

    public MyScreensViewModel(
        IScreenService screenService,
        IFundamentalService fundamentalService)
    {
        _screenService = screenService;
        _fundamentalService = fundamentalService;
    }

    public override async Task PreRender()
    {
        var session = Context.GetAspNetCoreContext().Session;
        // Načtení toast zprávy z session
        SuccessMessage = session.GetString("ToastMessage");
        var toastType = session.GetString("ToastType") ?? "info";
        // Smažeme toast ze session po načtení
        session.Remove("ToastMessage");
        session.Remove("ToastType");

        if (!Context.IsPostBack)
        {
            var ct = CancellationToken.None;

            ScreenTabs = await _screenService.GetUserScreensAsync(ct);

            if (ScreenTabs.Any())
            {
                ActiveScreenId = ScreenTabs.First().Id;
                await LoadScreenData(ActiveScreenId, ct);
            }
        }

        await base.PreRender();
    }

    private async Task LoadScreenData(int screenId, CancellationToken ct)
    {
        ActiveScreen = await _screenService.GetScreenDetailAsync(screenId, ct);

        var hitsDto = await _screenService.GetActiveHitsAsync(screenId, ct);
        ActiveHits = hitsDto.Select(h => new ScreenHitViewModel
        {
            Id = h.Id,
            Ticker = h.Ticker,
            Name = h.Name,
            DropPercent = h.DropPercent,
            IsNew = h.IsNew,
            DetectedAt = h.DetectedAt,
            TechnicalCriteria = h.TechnicalCriteria.Select(kv => new CriterionViewModel
            {
                Name = kv.Key,
                Value = kv.Value ? "ANO" : "NE",
                IsMet = kv.Value
            }).ToList(),
            FundamentalCriteria = h.FundamentalData.Select(kv => new CriterionViewModel
            {
                Name = kv.Key,
                Value = kv.Value,
                IsMet = true
            }).ToList(),
            MatchScore = h.MatchScore,
            MaxScore = h.MaxScore
        }).ToList();

        Stats = await _screenService.GetStatsAsync(screenId, ct);

        var historyDto = await _screenService.GetHistoryAsync(screenId, ct);
        History = historyDto.Select(h => new ScreenHistoryViewModel
        {
            Date = h.Date,
            Ticker = h.Ticker,
            EntryPrice = h.EntryPrice,
            CurrentPrice = h.CurrentPrice,
            Return = h.ReturnPercent,
            Status = h.Status,
            HeldDays = h.HoldingMonths
        }).ToList();
    }

    public async Task SwitchScreen(int screenId)
    {
        if (ActiveScreenId == screenId)
            return;

        ActiveScreenId = screenId;
        var ct = CancellationToken.None;
        await LoadScreenData(screenId, ct);
    }

    public async Task AddToWatchlist(string ticker)
    {
        var ct = CancellationToken.None;

        await Task.CompletedTask;
    }

    public async Task IgnoreHit(int hitId)
    {
        var ct = CancellationToken.None;

        ActiveHits = ActiveHits.Where(h => h.Id != hitId).ToList();

        await Task.CompletedTask;
    }

    public void ToggleHistory()
    {
        IsHistoryExpanded = !IsHistoryExpanded;
    }
}

public class ScreenHitViewModel
{
    public int Id { get; set; }
    public string Ticker { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal DropPercent { get; set; }
    public bool IsNew { get; set; }
    public DateTime DetectedAt { get; set; }
    public List<CriterionViewModel> TechnicalCriteria { get; set; } = new();
    public List<CriterionViewModel> FundamentalCriteria { get; set; } = new();
    public int MatchScore { get; set; }
    public int MaxScore { get; set; }
    public int TotalCriteria => TechnicalCriteria.Count + FundamentalCriteria.Count;
    public decimal MatchPercent => MaxScore > 0 ? (decimal)MatchScore / MaxScore * 100 : 0;
}

public class CriterionViewModel
{
    public string Name { get; set; } = "";
    public string Value { get; set; } = "";
    public bool IsMet { get; set; }
}

public class ScreenHistoryViewModel
{
    public DateTime Date { get; set; }
    public string Ticker { get; set; } = "";
    public decimal EntryPrice { get; set; }
    public decimal? CurrentPrice { get; set; }
    public decimal? Return { get; set; }
    public string Status { get; set; } = "";
    public int HeldDays { get; set; }
}
