using DotVVM.Framework.ViewModel;
using Newtonsoft.Json;
using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.DTO;
using System.Linq;

namespace OptimalyTrading.Web.ViewModels;

public class HistoryViewModel : TradingMasterPageViewModel
{
    private readonly ISignalService _signalService;

    public HistoryViewModel(ISignalService signalService)
    {
        _signalService = signalService;
    }

    // Stat cards
    public int TotalSignals { get; set; }
    public double HitRate { get; set; }
    public double AvgReturn { get; set; }
    public double SharpeRatio { get; set; }

    // Performance chart data
    public string PerformanceChartJson { get; set; } = string.Empty;

    // Filters
    public string FilterScreen { get; set; } = "all";
    public List<string> ScreenOptions { get; set; } = new() { "all", "Fallen Angel", "Forex Trend", "Sector Rotation" };
    public DateTime? FilterDateFrom { get; set; }
    public DateTime? FilterDateTo { get; set; }
    public string FilterDirection { get; set; } = "all";
    public List<string> DirectionOptions { get; set; } = new() { "all", "Long", "Short" };
    public string FilterStatus { get; set; } = "all";
    public List<string> StatusOptions { get; set; } = new() { "all", "Success", "Failure", "Open" };

    // Table
    public List<SignalHistoryDto> Signals { get; set; } = new();
    public int CurrentPage { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalPages { get; set; }
    public List<int> Pages { get; set; } = new();
    public string SortColumn { get; set; } = "date";
    public string SortDirection { get; set; } = "desc";

    public override async Task PreRender()
    {
        if (!Context.IsPostBack)
        {
            // Load statistics
            var stats = await _signalService.GetStatisticsAsync();
            TotalSignals = stats.TotalSignals;
            HitRate = stats.HitRate;
            AvgReturn = stats.AvgReturn;
            SharpeRatio = stats.SharpeRatio;

            // Load performance data
            var perfData = await _signalService.GetPerformanceDataAsync();
            PerformanceChartJson = Newtonsoft.Json.JsonConvert.SerializeObject(new
            {
                months = perfData.Months,
                total = perfData.TotalReturns.Select(r => (double)r).ToList(),
                fallenAngel = perfData.ScreenReturns.GetValueOrDefault("Fallen Angel", new List<decimal>()).Select(r => (double)r).ToList(),
                forexTrend = perfData.ScreenReturns.GetValueOrDefault("Forex Trend", new List<decimal>()).Select(r => (double)r).ToList(),
                counts = Enumerable.Repeat(0, perfData.Months.Count).ToList()
            });

            // Load initial signals
            await LoadSignals();
        }

        base.PreRender();
    }

    private async Task LoadSignals()
    {
        var result = await _signalService.GetHistoryAsync(
            screenName: FilterScreen != "all" ? FilterScreen : null,
            dateFrom: FilterDateFrom,
            dateTo: FilterDateTo,
            direction: FilterDirection != "all" ? FilterDirection : null,
            status: FilterStatus != "all" ? FilterStatus : null,
            page: CurrentPage,
            pageSize: PageSize,
            sortColumn: SortColumn,
            sortDirection: SortDirection
        );

        Signals = result.Signals.Select(s => new SignalHistoryDto(
            Date: s.Date,
            ScreenName: s.ScreenName,
            Ticker: s.Ticker,
            Direction: s.Direction,
            Confidence: s.Confidence,
            EntryPrice: s.EntryPrice,
            CurrentPrice: s.CurrentPrice,
            ReturnPercent: s.ReturnPercent,
            Status: s.Status
        )).ToList();

        if (PageSize > 0)
        {
            TotalPages = result.TotalCount == 0 ? 1 : (int)Math.Ceiling(result.TotalCount / (double)PageSize);
        }
        else
        {
            TotalPages = 1;
        }
        Pages = TotalPages > 0 ? Enumerable.Range(1, TotalPages).ToList() : new List<int>();
    }

    public async Task ApplyFilters()
    {
        CurrentPage = 1;
        await LoadSignals();
    }

    public async Task ResetFilters()
    {
        FilterScreen = "all";
        FilterDateFrom = null;
        FilterDateTo = null;
        FilterDirection = "all";
        FilterStatus = "all";
        CurrentPage = 1;
        await LoadSignals();
    }

    public async Task ChangePage(int page)
    {
        CurrentPage = page;
        await LoadSignals();
    }

    public async Task SortBy(string column)
    {
        if (SortColumn == column)
        {
            SortDirection = SortDirection == "asc" ? "desc" : "asc";
        }
        else
        {
            SortColumn = column;
            SortDirection = "desc";
        }
        await LoadSignals();
    }
}
