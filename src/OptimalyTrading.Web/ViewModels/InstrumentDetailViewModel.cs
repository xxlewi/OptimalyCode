using System.Text.Json;
using DotVVM.Framework.Routing;
using DotVVM.Framework.ViewModel;
using DotVVM.Framework.Hosting;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;
using OptimalyTrading.DTO;

namespace OptimalyTrading.Web.ViewModels;

public class InstrumentDetailViewModel : TradingMasterPageViewModel
{
    private readonly IMarketDataService _marketDataService;
    private readonly ITechnicalAnalysisService _technicalAnalysisService;
    private readonly IFundamentalService _fundamentalService;
    private readonly ISentimentService _sentimentService;
    private readonly ICorrelationService _correlationService;
    private readonly ISignalService _signalService;

    [FromRoute("Ticker")]
    public string Ticker { get; set; } = string.Empty;

    public Instrument? InstrumentData { get; set; }

    public decimal CurrentPrice { get; set; }

    public decimal PreviousClose { get; set; }

    public InstrumentViewModel Instrument => new InstrumentViewModel(InstrumentData, CurrentPrice, PreviousClose);

    public Signal? OverallSignalData { get; set; }

    public SignalViewModel OverallSignal => new SignalViewModel(
        OverallSignalData,
        InstrumentData,
        SentimentData,
        IndicatorsByTimeframe,
        FundamentalsData,
        CurrentPrice);

    public string CandlesJson { get; set; } = "[]";

    public string SelectedTimeframe { get; set; } = "D1";

    public bool ShowSma { get; set; } = true;

    public bool ShowBollingerBands { get; set; } = false;

    public bool ShowVolume { get; set; } = true;

    public string ActiveTab { get; set; } = "technical";

    public Dictionary<Timeframe, TechnicalIndicators> IndicatorsByTimeframe { get; set; } = new();

    public IndicatorsViewModel Indicators => new IndicatorsViewModel(IndicatorsByTimeframe);

    public FundamentalData? FundamentalsData { get; set; }

    public FundamentalsViewModel Fundamentals => new FundamentalsViewModel(FundamentalsData, EarningsHistoryData, InsiderTradesData);

    public List<FundamentalData> EarningsHistoryData { get; set; } = new();

    public List<InsiderTrade> InsiderTradesData { get; set; } = new();

    public SentimentScore? SentimentData { get; set; }

    public SentimentViewModel Sentiment => new SentimentViewModel(SentimentData);

    public List<CorrelationPairDto> TopCorrelations { get; set; } = new();

    public bool ShowFundamentals => InstrumentData?.MarketType != MarketType.Forex;

    public bool IsLoading { get; set; }

    public string? ErrorMessage { get; set; }

    public InstrumentDetailViewModel(
        IMarketDataService marketDataService,
        ITechnicalAnalysisService technicalAnalysisService,
        IFundamentalService fundamentalService,
        ISentimentService sentimentService,
        ICorrelationService correlationService,
        ISignalService signalService)
    {
        _marketDataService = marketDataService;
        _technicalAnalysisService = technicalAnalysisService;
        _fundamentalService = fundamentalService;
        _sentimentService = sentimentService;
        _correlationService = correlationService;
        _signalService = signalService;
    }

    public override async Task PreRender()
    {
        if (!Context.IsPostBack)
        {
            await LoadDataAsync();
        }

        await base.PreRender();
    }

    private async Task LoadDataAsync()
    {
        IsLoading = true;
        ErrorMessage = null;

        try
        {
            var instruments = await _marketDataService.GetInstrumentsAsync();
            InstrumentData = instruments.FirstOrDefault(i => i.Ticker == Ticker);

            if (InstrumentData == null)
            {
                ErrorMessage = $"Instrument {Ticker} nebyl nalezen.";
                return;
            }

            var signalsTask = _signalService.GetSignalsAsync(InstrumentData.Id);
            var candlesTask = LoadCandlesAsync();
            var indicatorsTask = _technicalAnalysisService.GetMTFAnalysisAsync(InstrumentData.Id);
            var sentimentTask = _sentimentService.GetSentimentAsync(InstrumentData.Id);

            await Task.WhenAll(signalsTask, candlesTask, indicatorsTask, sentimentTask);

            var signals = await signalsTask;
            OverallSignalData = signals.FirstOrDefault();

            IndicatorsByTimeframe = await indicatorsTask;
            SentimentData = await sentimentTask;

            if (ShowFundamentals)
            {
                FundamentalsData = await _fundamentalService.GetFundamentalsAsync(InstrumentData.Id);
                EarningsHistoryData = await _fundamentalService.GetEarningsHistoryAsync(InstrumentData.Id, 4);
                InsiderTradesData = await _fundamentalService.GetInsiderTradesAsync(InstrumentData.Id, 10);
            }

            await LoadCorrelationsAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Chyba při načítání dat: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task LoadCandlesAsync()
    {
        if (InstrumentData == null) return;

        var timeframe = ParseTimeframe(SelectedTimeframe);
        var candles = await _marketDataService.GetCandlesAsync(InstrumentData.Id, timeframe, 200);

        if (candles.Any())
        {
            var lastCandle = candles.Last();
            CurrentPrice = lastCandle.Close;

            if (candles.Count >= 2)
            {
                PreviousClose = candles[candles.Count - 2].Close;
            }
            else
            {
                PreviousClose = lastCandle.Open;
            }
        }

        var candleData = candles.Select(c => new
        {
            time = new DateTimeOffset(c.Timestamp).ToUnixTimeSeconds(),
            open = c.Open,
            high = c.High,
            low = c.Low,
            close = c.Close,
            volume = c.Volume
        }).ToList();

        CandlesJson = JsonSerializer.Serialize(candleData);
    }

    private async Task LoadCorrelationsAsync()
    {
        if (InstrumentData == null) return;

        var topCorrelations = await _correlationService.GetTopCorrelations(Ticker, 5);

        TopCorrelations = topCorrelations.Select(c =>
        {
            var abs = Math.Abs(c.Correlation);
            var strength = abs > 0.8 ? "silná" : abs > 0.5 ? "střední" : "slabá";
            var direction = c.Correlation > 0 ? "pozitivní" : "negativní";

            return new CorrelationPairDto
            {
                Ticker = c.Ticker,
                Correlation = c.Correlation,
                CorrelationFormatted = c.Correlation >= 0 ? $"+{c.Correlation:F2}" : $"{c.Correlation:F2}",
                CorrelationWidthStyle = $"width: {Math.Abs(c.Correlation) * 100}%",
                CorrelationLabel = $"{strength} {direction}"
            };
        }).ToList();
    }

    public async Task ChangeTimeframe(string timeframe)
    {
        SelectedTimeframe = timeframe;
        await LoadCandlesAsync();
    }

    public void SwitchTab(string tab)
    {
        ActiveTab = tab;
    }

    public void AddToWatchlist()
    {
    }

    private Timeframe ParseTimeframe(string tf)
    {
        return tf switch
        {
            "M1" => Timeframe.M1,
            "M5" => Timeframe.M5,
            "M15" => Timeframe.M15,
            "H1" => Timeframe.H1,
            "H4" => Timeframe.H4,
            "D1" => Timeframe.D1,
            "W1" => Timeframe.W1,
            _ => Timeframe.D1
        };
    }
}

public class InstrumentViewModel
{
    private readonly Instrument? _instrument;
    private readonly decimal _currentPrice;
    private readonly decimal _previousClose;

    public InstrumentViewModel(Instrument? instrument, decimal currentPrice, decimal previousClose)
    {
        _instrument = instrument;
        _currentPrice = currentPrice;
        _previousClose = previousClose;
    }

    public string Ticker => _instrument?.Ticker ?? "";
    public string Name => _instrument?.Name ?? "";
    public MarketType MarketType => _instrument?.MarketType ?? MarketType.Stock;

    public decimal CurrentPrice => _currentPrice;
    public decimal DailyChangePercent => _previousClose != 0 ? ((_currentPrice - _previousClose) / _previousClose) * 100 : 0;
    public string DailyChangePercentFormatted => DailyChangePercent >= 0 ? $"+{DailyChangePercent:F1}%" : $"{DailyChangePercent:F1}%";
}

public class SignalViewModel
{
    private readonly Signal? _signal;
    private readonly Instrument? _instrument;
    private readonly SentimentScore? _sentimentData;
    private readonly Dictionary<Timeframe, TechnicalIndicators> _indicatorsByTimeframe;
    private readonly FundamentalData? _fundamentalData;
    private readonly decimal _currentPrice;

    public SignalViewModel(
        Signal? signal,
        Instrument? instrument,
        SentimentScore? sentimentData,
        Dictionary<Timeframe, TechnicalIndicators> indicatorsByTimeframe,
        FundamentalData? fundamentalData,
        decimal currentPrice)
    {
        _signal = signal;
        _instrument = instrument;
        _sentimentData = sentimentData;
        _indicatorsByTimeframe = indicatorsByTimeframe;
        _fundamentalData = fundamentalData;
        _currentPrice = currentPrice;
    }

    public int Direction => _signal != null ? (int)_signal.Direction : 0;
    public decimal Confidence => _signal?.Confidence ?? 0;
    public string ConfidenceWidthStyle => $"width: {Confidence}%";

    public int TechnicalDirection
    {
        get
        {
            if (!_indicatorsByTimeframe.ContainsKey(Timeframe.D1)) return 0;
            var ind = _indicatorsByTimeframe[Timeframe.D1];

            var rsiSignal = ind.RSI > 70 ? -1 : ind.RSI < 30 ? 1 : 0;
            var macdSignal = ind.MACD > 0 ? 1 : ind.MACD < 0 ? -1 : 0;
            var adxStrength = ind.ADX > 25 ? 1 : 0;

            var combinedSignal = (rsiSignal + macdSignal) / 2.0m;
            if (adxStrength == 0) return 0;

            return combinedSignal > 0.3m ? 1 : combinedSignal < -0.3m ? -1 : 0;
        }
    }

    public string TechnicalReason
    {
        get
        {
            if (!_indicatorsByTimeframe.ContainsKey(Timeframe.D1)) return "";
            var ind = _indicatorsByTimeframe[Timeframe.D1];
            return $"(ADX {ind.ADX:F0}, RSI {ind.RSI:F0})";
        }
    }

    public int FundamentalStrength
    {
        get
        {
            if (_fundamentalData == null) return 0;

            var peScore = _fundamentalData.PE.HasValue && _fundamentalData.PE < 25 ? 1 : -1;
            var deScore = _fundamentalData.DebtToEquity.HasValue && _fundamentalData.DebtToEquity < 0.5m ? 1 : -1;
            var epsScore = _fundamentalData.EPS.HasValue && _fundamentalData.EPS > 0 ? 1 : -1;

            var totalScore = (peScore + deScore + epsScore) / 3.0m;
            return totalScore > 0.3m ? 1 : totalScore < -0.3m ? -1 : 0;
        }
    }

    public string FundamentalReason
    {
        get
        {
            if (_fundamentalData == null) return "";
            var epsGrowth = _fundamentalData.EPS.HasValue ? (_fundamentalData.EPS.Value > 0 ? "+100%" : "0%") : "N/A";
            var de = _fundamentalData.DebtToEquity.HasValue ? $"D/E {_fundamentalData.DebtToEquity:F2}" : "D/E N/A";
            return $"(EPS {epsGrowth}, {de})";
        }
    }

    public decimal SentimentScore => _sentimentData != null ? _sentimentData.Score / 100m : 0;
    public string SentimentScoreFormatted => SentimentScore >= 0 ? $"+{SentimentScore:F1}" : $"{SentimentScore:F1}";
    public string SentimentReason
    {
        get
        {
            var score = SentimentScore;
            if (score > 0.6m) return "(velmi pozitivní)";
            if (score > 0.3m) return "(pozitivní)";
            if (score > -0.3m) return "(neutrální)";
            if (score > -0.6m) return "(negativní)";
            return "(velmi negativní)";
        }
    }
    public bool IsSentimentPositive => SentimentScore > 0.3m;
    public bool IsSentimentNegative => SentimentScore < -0.3m;
    public bool IsSentimentNeutral => SentimentScore >= -0.3m && SentimentScore <= 0.3m;

    public int MlDirection => Direction;
    public decimal MlConfidence => Confidence;

    public decimal EntryPrice => _currentPrice;
    public decimal StopLoss => _signal?.StopLoss ?? 0;
    public decimal TakeProfit => _signal?.TakeProfit ?? 0;

    public string StopLossPercent
    {
        get
        {
            if (_currentPrice == 0 || StopLoss == 0) return "0%";
            var percent = ((StopLoss - _currentPrice) / _currentPrice) * 100;
            return percent >= 0 ? $"+{percent:F1}%" : $"{percent:F1}%";
        }
    }

    public string StopLossDiff
    {
        get
        {
            if (StopLoss == 0) return "$0";
            var diff = StopLoss - _currentPrice;
            return diff >= 0 ? $"+${diff:F0}" : $"-${Math.Abs(diff):F0}";
        }
    }

    public string TakeProfitPercent
    {
        get
        {
            if (_currentPrice == 0 || TakeProfit == 0) return "0%";
            var percent = ((TakeProfit - _currentPrice) / _currentPrice) * 100;
            return percent >= 0 ? $"+{percent:F1}%" : $"{percent:F1}%";
        }
    }

    public string TakeProfitDiff
    {
        get
        {
            if (TakeProfit == 0) return "$0";
            var diff = TakeProfit - _currentPrice;
            return diff >= 0 ? $"+${diff:F0}" : $"-${Math.Abs(diff):F0}";
        }
    }

    public string RiskRewardRatio
    {
        get
        {
            if (_currentPrice == 0 || StopLoss == 0 || TakeProfit == 0) return "0";
            var risk = Math.Abs(_currentPrice - StopLoss);
            var reward = Math.Abs(TakeProfit - _currentPrice);
            if (risk == 0) return "0";
            return (reward / risk).ToString("F1");
        }
    }
}

public class FundamentalsViewModel
{
    private readonly FundamentalData? _data;
    private readonly List<FundamentalData> _earningsHistoryData;
    private readonly List<InsiderTrade> _insiderTradesData;

    public FundamentalsViewModel(FundamentalData? data, List<FundamentalData> earningsHistoryData, List<InsiderTrade> insiderTradesData)
    {
        _data = data;
        _earningsHistoryData = earningsHistoryData;
        _insiderTradesData = insiderTradesData;
    }

    public decimal PeRatio => _data?.PE ?? 45.2m;
    public decimal PeRatioSector => 38.0m;
    public string PeRatioRating => "Nadhodnoceno";

    public decimal PegRatio => _data?.PEG ?? 1.8m;
    public decimal PegRatioSector => 2.1m;
    public string PegRatioRating => "OK";

    public decimal PsRatio => 28.5m;
    public decimal PsRatioSector => 15.2m;
    public string PsRatioRating => "Vysoké";

    public decimal EvEbitda => 42.1m;
    public decimal EvEbitdaSector => 32.0m;
    public string EvEbitdaRating => "Vysoké";

    public decimal DebtEquity => _data?.DebtToEquity ?? 0.41m;
    public decimal DebtEquitySector => 0.85m;
    public string DebtEquityRating => "Nízké (dobré)";

    public string FreeCashFlow => "$28.5B";
    public string FreeCashFlowRating => "Silný";

    public string RevenueGrowth => "+122%";
    public string RevenueGrowthSector => "+15%";
    public string RevenueGrowthRating => "Vynikající";

    public string EpsGrowth => "+168%";
    public string EpsGrowthSector => "+12%";
    public string EpsGrowthRating => "Vynikající";

    public List<EarningsHistoryItem> EarningsHistory
    {
        get
        {
            return _earningsHistoryData.Select((data, index) =>
            {
                var quarter = $"Q{4 - index} 2025";
                var epsActual = data.EPS ?? 0;
                var epsEstimate = epsActual * 0.95m;
                var surprise = epsEstimate != 0 ? ((epsActual - epsEstimate) / epsEstimate) * 100 : 0;
                var priceReaction = surprise * 0.8m;

                var roundedSurprise = Math.Round(surprise, 1);
                var surpriseFormatted = surprise >= 0 ? $"+{roundedSurprise}%" : $"{roundedSurprise}%";

                var roundedReaction = Math.Round(priceReaction, 1);
                var reactionFormatted = priceReaction >= 0 ? $"+{roundedReaction}%" : $"{roundedReaction}%";

                return new EarningsHistoryItem
                {
                    Quarter = quarter,
                    EpsEstimate = $"${epsEstimate:F2}",
                    EpsActual = $"${epsActual:F2}",
                    Surprise = surprise,
                    SurpriseFormatted = surpriseFormatted,
                    PriceReaction = priceReaction,
                    PriceReactionFormatted = reactionFormatted
                };
            }).ToList();
        }
    }

    public List<InsiderTradeItem> InsiderTrades
    {
        get
        {
            return _insiderTradesData.Select(trade => new InsiderTradeItem
            {
                Date = trade.Date.ToString("dd.MM."),
                Name = trade.Name,
                Type = trade.TradeType,
                Shares = trade.Shares.ToString("N0"),
                Price = $"${trade.Price:F0}"
            }).ToList();
        }
    }
}

public class EarningsHistoryItem
{
    public string Quarter { get; set; } = "";
    public string EpsEstimate { get; set; } = "";
    public string EpsActual { get; set; } = "";
    public decimal Surprise { get; set; }
    public string SurpriseFormatted { get; set; } = "";
    public decimal PriceReaction { get; set; }
    public string PriceReactionFormatted { get; set; } = "";
}

public class InsiderTradeItem
{
    public string Date { get; set; } = "";
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public string Shares { get; set; } = "";
    public string Price { get; set; } = "";
}

public class SentimentViewModel
{
    private readonly SentimentScore? _data;

    public SentimentViewModel(SentimentScore? data)
    {
        _data = data;
    }

    public decimal OverallScore => _data != null ? _data.Score / 100m : 0.7m;
    public string OverallScoreFormatted => OverallScore >= 0 ? $"+{OverallScore}" : $"{OverallScore}";
    public string OverallScoreWidthStyle => $"width: {(OverallScore + 1) * 50}%";
    public string OverallLabel
    {
        get
        {
            var score = OverallScore;
            if (score > 0.6m) return "Velmi pozitivní";
            if (score > 0.3m) return "Pozitivní";
            if (score > -0.3m) return "Neutrální";
            if (score > -0.6m) return "Negativní";
            return "Velmi negativní";
        }
    }

    public List<SentimentSourceItem> Sources
    {
        get
        {
            var sources = new[]
            {
                new { Name = "News headlines", Score = 0.65m, Count = 45, Trend = "Rostoucí" },
                new { Name = "Analyst ratings", Score = 0.80m, Count = 12, Trend = "Stabilní" },
                new { Name = "Social media", Score = 0.55m, Count = 1250, Trend = "Rostoucí" },
                new { Name = "SEC Filings", Score = 0.40m, Count = 3, Trend = "Stabilní" }
            };

            return sources.Select(s => new SentimentSourceItem
            {
                Name = s.Name,
                Score = s.Score,
                ScoreFormatted = s.Score >= 0 ? $"+{s.Score}" : $"{s.Score}",
                ScoreWidthStyle = $"width: {(s.Score + 1) * 50}%",
                Count = s.Count,
                Trend = s.Trend
            }).ToList();
        }
    }

    public List<NewsItem> RecentNews
    {
        get
        {
            var news = new[]
            {
                new { Headline = "NVIDIA beats earnings expectations, AI demand surges", Score = 0.9m },
                new { Headline = "Data center revenue up 400% YoY", Score = 0.8m },
                new { Headline = "Jensen Huang sells $100M in shares", Score = -0.3m }
            };

            return news.Select(n => new NewsItem
            {
                Headline = n.Headline,
                Score = n.Score,
                ScoreFormatted = n.Score >= 0 ? $"+{n.Score}" : $"{n.Score}",
                IsPositive = n.Score > 0.3m,
                IsNegative = n.Score < -0.3m,
                IsNeutral = n.Score >= -0.3m && n.Score <= 0.3m
            }).ToList();
        }
    }
}

public class SentimentSourceItem
{
    public string Name { get; set; } = "";
    public decimal Score { get; set; }
    public string ScoreFormatted { get; set; } = "";
    public string ScoreWidthStyle { get; set; } = "";
    public int Count { get; set; }
    public string Trend { get; set; } = "";
}

public class NewsItem
{
    public string Headline { get; set; } = "";
    public decimal Score { get; set; }
    public string ScoreFormatted { get; set; } = "";
    public bool IsPositive { get; set; }
    public bool IsNegative { get; set; }
    public bool IsNeutral { get; set; }
}


public class IndicatorsViewModel
{
    private readonly Dictionary<Timeframe, TechnicalIndicators> _data;

    public IndicatorsViewModel(Dictionary<Timeframe, TechnicalIndicators> data)
    {
        _data = data;
    }

    private TechnicalIndicators? GetD1() => _data.ContainsKey(Timeframe.D1) ? _data[Timeframe.D1] : null;
    private TechnicalIndicators? GetH4() => _data.ContainsKey(Timeframe.H4) ? _data[Timeframe.H4] : null;

    public decimal RsiD1 => GetD1()?.RSI ?? 0;
    public string RsiD1Signal
    {
        get
        {
            var val = RsiD1;
            if (val > 70) return "Překoupeno";
            if (val < 30) return "Přeprodáno";
            return "Neutral";
        }
    }

    public decimal RsiH4 => GetH4()?.RSI ?? 0;
    public string RsiH4Signal
    {
        get
        {
            var val = RsiH4;
            if (val > 70) return "Překoupeno";
            if (val < 30) return "Přeprodáno";
            return "Neutral";
        }
    }

    public decimal MacdD1 => GetD1()?.MACD ?? 0;
    public string MacdD1Signal => MacdD1 > 0 ? "Bullish" : MacdD1 < 0 ? "Bearish" : "Neutral";

    public decimal MacdH4 => GetH4()?.MACD ?? 0;
    public string MacdH4Signal => MacdH4 > 0 ? "Bullish" : MacdH4 < 0 ? "Bearish" : "Neutral";

    public decimal AdxD1 => GetD1()?.ADX ?? 0;
    public string AdxD1Signal
    {
        get
        {
            var val = AdxD1;
            if (val > 40) return "Velmi silný";
            if (val > 25) return "Silný";
            return "Slabý";
        }
    }

    public decimal AdxH4 => GetH4()?.ADX ?? 0;
    public string AdxH4Signal
    {
        get
        {
            var val = AdxH4;
            if (val > 40) return "Velmi silný";
            if (val > 25) return "Silný";
            return "Slabý";
        }
    }

    public decimal Sma20D1 => GetD1()?.SMA20 ?? 0;
    public string Sma20D1Position => "Nad";

    public decimal Sma20H4 => GetH4()?.SMA20 ?? 0;
    public string Sma20H4Position => "Nad";

    public decimal Sma50D1 => GetD1()?.SMA50 ?? 0;
    public string Sma50D1Position => "Nad";

    public decimal Sma50H4 => GetH4()?.SMA50 ?? 0;
    public string Sma50H4Position => "Nad";

    public decimal Sma200D1 => GetD1()?.SMA200 ?? 0;
    public string Sma200D1Position => "Nad";

    public decimal Sma200H4 => GetH4()?.SMA200 ?? 0;
    public string Sma200H4Position => "Nad";

    public string BollingerD1
    {
        get
        {
            var ind = GetD1();
            if (ind == null) return "-";
            return $"${ind.BBLower:F2}-${ind.BBUpper:F2}";
        }
    }
    public string BollingerD1Position => "Střed";

    public string BollingerH4
    {
        get
        {
            var ind = GetH4();
            if (ind == null) return "-";
            return $"${ind.BBLower:F2}-${ind.BBUpper:F2}";
        }
    }
    public string BollingerH4Position => "Horní";

    public decimal AtrD1 => GetD1()?.ATR ?? 0;
    public string AtrD1Signal => "Vysoká";

    public decimal AtrH4 => GetH4()?.ATR ?? 0;
    public string AtrH4Signal => "Střední";

    public string StochasticD1 => "72/68";
    public string StochasticD1Signal => "Neutral";

    public string StochasticH4 => "65/60";
    public string StochasticH4Signal => "Neutral";
}
