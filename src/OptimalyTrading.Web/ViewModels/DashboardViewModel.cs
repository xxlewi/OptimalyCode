#nullable enable

using DotVVM.Framework.ViewModel;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.DTO;

namespace OptimalyTrading.Web.ViewModels;

public class DashboardViewModel : TradingMasterPageViewModel
{
    private readonly IMarketRegimeService _regimeService;
    private readonly IAlertService _alertService;
    private readonly ISignalService _signalService;
    private readonly IEconomicCalendarService _calendarService;

    public MarketRegimeDto CurrentRegime { get; set; } = new MarketRegimeDto();
    public bool HasRegime { get; set; }
    public List<AlertDto> ActiveAlerts { get; set; } = new();
    public List<SignalDto> TodaySignals { get; set; } = new();
    public List<SectorPerformanceDto> Sectors { get; set; } = new();
    public List<EconomicEventDto> UpcomingEvents { get; set; } = new();
    public int UnreadAlertCount { get; set; }
    public int FirstUnreadAlertId { get; set; }
    public bool HasHighImpactEvents { get; set; }
    public string TodayDateText { get; set; } = DateTime.Today.ToString("dd.MM.yyyy");

    public DashboardViewModel(
        IMarketRegimeService regimeService,
        IAlertService alertService,
        ISignalService signalService,
        IEconomicCalendarService calendarService)
    {
        _regimeService = regimeService;
        _alertService = alertService;
        _signalService = signalService;
        _calendarService = calendarService;
    }

    public override async Task PreRender()
    {
        if (!Context.IsPostBack)
        {
            var ct = CancellationToken.None;

            var regimeTask = _regimeService.GetCurrentRegimeAsync(ct);
            var alertsTask = _alertService.GetAlertsAsync(ct: ct);
            var signalsTask = _signalService.GetSignalsAsync(ct: ct);
            var sectorsTask = _regimeService.GetSectorsAsync(ct);
            var eventsTask = _calendarService.GetUpcomingEventsAsync(30, ct);

            await Task.WhenAll(regimeTask, alertsTask, signalsTask, sectorsTask, eventsTask);

            var regime = await regimeTask;
            if (regime != null)
            {
                CurrentRegime = new MarketRegimeDto
                {
                    RegimeType = regime.RegimeType,
                    VIX = regime.VIX,
                    VIXChange = regime.VIXChange,
                    SPY = regime.SPYValue,
                    SPYChange = regime.SPYChange,
                    DXY = regime.DXYValue,
                    DXYChange = regime.DXYChange
                };
                HasRegime = true;
            }

            var alerts = await alertsTask;
            ActiveAlerts = alerts.Select(a => new AlertDto
            {
                Id = a.Id,
                Title = a.Message,
                Message = a.Message,
                TriggeredAt = a.TriggeredAt,
                TriggeredAtFormattedText = a.TriggeredAt.ToString("dd.MM. HH:mm"),
                IsRead = a.ReadAt != null,
                Channel = a.Channel,
                RelatedTicker = null
            }).ToList();
            UnreadAlertCount = ActiveAlerts.Count(a => !a.IsRead);
            FirstUnreadAlertId = ActiveAlerts.FirstOrDefault(a => !a.IsRead)?.Id ?? 0;

            var signals = await signalsTask;
            TodaySignals = signals.Take(5).Select(s => new SignalDto
            {
                Id = s.Id,
                Ticker = s.Instrument?.Ticker ?? "",
                Direction = s.Direction,
                Confidence = (int)s.Confidence,
                EntryPrice = 0m,
                StopLoss = s.StopLoss ?? 0m,
                TakeProfit = s.TakeProfit ?? 0m,
                RiskRewardRatio = 0m,
                GeneratedAt = s.GeneratedAt,
                GeneratedAtFormattedText = s.GeneratedAt.ToString("dd.MM. HH:mm"),
                Modules = s.Modules.Split(',', StringSplitOptions.RemoveEmptyEntries)
            }).ToList();

            var sectors = await sectorsTask;
            Sectors = sectors.Select(sec => new SectorPerformanceDto
            {
                Ticker = sec.ETFTicker,
                Name = sec.SectorName,
                Change = sec.ChangePercent,
                Momentum = sec.Momentum
            }).ToList();

            var events = await eventsTask;
            UpcomingEvents = events.Take(5).Select(e => new EconomicEventDto
            {
                Id = e.Id,
                Name = e.Name,
                EventDateTime = e.EventDateTime,
                EventDateTimeText = e.EventDateTime.ToString("dd.MM.yyyy HH:mm"),
                Impact = e.Impact == "High" ? EventImpact.High
                       : e.Impact == "Medium" ? EventImpact.Medium
                       : EventImpact.Low,
                Currency = e.Currency,
                AffectedMarkets = e.Currency == "USD"
                    ? new[] { "Forex", "Akcie" }
                    : new[] { "Forex" }
            }).ToList();
            HasHighImpactEvents = UpcomingEvents.Any(e => e.Impact == EventImpact.High);
        }

        await base.PreRender();
    }

    public async Task MarkAlertRead(int alertId)
    {
        await _alertService.MarkReadAsync(alertId, CancellationToken.None);
        var alerts = await _alertService.GetAlertsAsync(ct: CancellationToken.None);
        ActiveAlerts = alerts.Select(a => new AlertDto
        {
            Id = a.Id,
            Title = a.Message,
            Message = a.Message,
            TriggeredAt = a.TriggeredAt,
            TriggeredAtFormattedText = a.TriggeredAt.ToString("dd.MM. HH:mm"),
            IsRead = a.ReadAt != null,
            Channel = a.Channel,
            RelatedTicker = null
        }).ToList();
        UnreadAlertCount = ActiveAlerts.Count(a => !a.IsRead);
        FirstUnreadAlertId = ActiveAlerts.FirstOrDefault(a => !a.IsRead)?.Id ?? 0;
    }
}
