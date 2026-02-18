#nullable enable

using DotVVM.Framework.ViewModel;
using OptimalyTrading.Domain.DTOs;
using OptimalyTrading.Domain.Interfaces;

namespace OptimalyTrading.Web.ViewModels;

public class MarketOverviewViewModel : TradingMasterPageViewModel
{
    private readonly IMarketDataService _marketDataService;
    private readonly ICorrelationService _correlationService;
    private readonly IEconomicCalendarService _calendarService;

    public InstrumentPriceDto SpySummary { get; set; } = new InstrumentPriceDto();
    public InstrumentPriceDto DxySummary { get; set; } = new InstrumentPriceDto();
    public InstrumentPriceDto VixSummary { get; set; } = new InstrumentPriceDto();
    public SectorDetailDto TopSector { get; set; } = new SectorDetailDto();

    public string SpyPriceFormatted => SpySummary.Price.ToString("F2");
    public string DxyPriceFormatted => DxySummary.Price.ToString("F2");
    public string VixPriceFormatted => VixSummary.Price.ToString("F2");

    public string CorrelationMatrixJson
    {
        get
        {
            var rows = CorrelationMatrix.GetLength(0);
            var cols = CorrelationMatrix.GetLength(1);
            var jagged = new double[rows][];
            for (int i = 0; i < rows; i++)
            {
                jagged[i] = new double[cols];
                for (int j = 0; j < cols; j++)
                {
                    jagged[i][j] = CorrelationMatrix[i, j];
                }
            }
            return System.Text.Json.JsonSerializer.Serialize(jagged);
        }
    }

    public string CorrelationLabelsJson => System.Text.Json.JsonSerializer.Serialize(CorrelationLabels);

    public string ActiveTab { get; set; } = "forex";

    public List<InstrumentPriceDto> ForexPairs { get; set; } = new();
    public List<CurrencyStrengthDto> CurrencyStrength { get; set; } = new();
    public double[,] CorrelationMatrix { get; set; } = new double[0, 0];
    public List<string> CorrelationLabels { get; set; } = new();

    public List<InstrumentPriceDto> Indices { get; set; } = new();
    public List<InstrumentPriceDto> TopMovers { get; set; } = new();
    public List<EarningsEventDto> EarningsCalendar { get; set; } = new();

    public List<SectorDetailDto> Sectors { get; set; } = new();

    public MarketOverviewViewModel(
        IMarketDataService marketDataService,
        ICorrelationService correlationService,
        IEconomicCalendarService calendarService)
    {
        _marketDataService = marketDataService;
        _correlationService = correlationService;
        _calendarService = calendarService;
    }

    public override async Task PreRender()
    {
        if (!Context.IsPostBack)
        {
            await LoadSummaryData();
            await LoadTabData(ActiveTab);
        }

        await base.PreRender();
    }

    private async Task LoadSummaryData()
    {
        var ct = CancellationToken.None;
        var indices = await _marketDataService.GetIndicesAsync(ct);
        var sectors = await _marketDataService.GetSectorsAsync(ct);

        SpySummary = indices.FirstOrDefault(i => i.Ticker == "SPY") ?? new InstrumentPriceDto();
        DxySummary = indices.FirstOrDefault(i => i.Ticker == "DXY") ?? new InstrumentPriceDto();
        VixSummary = indices.FirstOrDefault(i => i.Ticker == "VIX") ?? new InstrumentPriceDto();
        TopSector = sectors.FirstOrDefault() ?? new SectorDetailDto();
    }

    private async Task LoadTabData(string tab)
    {
        var ct = CancellationToken.None;

        switch (tab)
        {
            case "forex":
                ForexPairs = await _marketDataService.GetForexPairsAsync(ct);
                CurrencyStrength = await _marketDataService.GetCurrencyStrengthAsync(ct);
                var majorPairs = new List<string> { "EUR/USD", "GBP/USD", "USD/JPY", "USD/CHF", "AUD/USD", "USD/CAD", "NZD/USD" };
                var (matrix, labels) = await _correlationService.GetCorrelationMatrix(majorPairs, ct);
                CorrelationMatrix = matrix;
                CorrelationLabels = labels;
                break;

            case "stocks":
                Indices = await _marketDataService.GetIndicesAsync(ct);
                TopMovers = await _marketDataService.GetTopMoversAsync(ct);
                var from = DateTime.Today;
                var to = DateTime.Today.AddDays(7);
                EarningsCalendar = await _calendarService.GetEarningsCalendar(from, to, ct);
                break;

            case "sectors":
                Sectors = await _marketDataService.GetSectorsAsync(ct);
                break;
        }
    }

    public async Task SwitchTab(string tab)
    {
        ActiveTab = tab;
        await LoadTabData(tab);
    }
}
