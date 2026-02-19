using AutoMapper;
using OptimalyTrading.Domain.DTOs;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Domain.Models;
using OptimalyTrading.DTO;

namespace OptimalyTrading.UtilitiesLayer.MappingProfiles;

public class AppMappingProfile : Profile
{
    public AppMappingProfile()
    {
        // Market Overview mappings
        CreateMap<Instrument, InstrumentPriceDto>()
            .ForMember(d => d.Ticker, opt => opt.MapFrom(s => s.Ticker))
            .ForMember(d => d.Name, opt => opt.MapFrom(s => s.Name))
            .ForMember(d => d.Price, opt => opt.Ignore())
            .ForMember(d => d.Change, opt => opt.Ignore())
            .ForMember(d => d.ChangePercent, opt => opt.Ignore())
            .ForMember(d => d.DayHigh, opt => opt.Ignore())
            .ForMember(d => d.DayLow, opt => opt.Ignore())
            .ForMember(d => d.SignalDirection, opt => opt.Ignore())
            .ForMember(d => d.SparklineData, opt => opt.Ignore());

        CreateMap<SectorPerformance, SectorDetailDto>()
            .ForMember(d => d.SectorName, opt => opt.MapFrom(s => s.SectorName))
            .ForMember(d => d.Etf, opt => opt.MapFrom(s => s.ETFTicker))
            .ForMember(d => d.Change1D, opt => opt.MapFrom(s => s.ChangePercent))
            .ForMember(d => d.Change1W, opt => opt.Ignore())
            .ForMember(d => d.Change1M, opt => opt.Ignore())
            .ForMember(d => d.Change3M, opt => opt.Ignore());

        CreateMap<EconomicEvent, EarningsEventDto>()
            .ForMember(d => d.Date, opt => opt.MapFrom(s => s.EventDateTime))
            .ForMember(d => d.Ticker, opt => opt.Ignore())
            .ForMember(d => d.CompanyName, opt => opt.MapFrom(s => s.Name))
            .ForMember(d => d.Timing, opt => opt.Ignore())
            .ForMember(d => d.EstimatedEps, opt => opt.Ignore())
            .ForMember(d => d.PreviousEps, opt => opt.Ignore());

        // Entity -> DTO mappings
        // Placeholder pro budoucí DTO třídy

        // Instrument mappings
        // CreateMap<Instrument, InstrumentDto>();
        // CreateMap<CreateInstrumentDto, Instrument>()
        //     .ForMember(d => d.Id, opt => opt.Ignore());
        // CreateMap<UpdateInstrumentDto, Instrument>()
        //     .ForMember(d => d.Id, opt => opt.Ignore());

        // Candle mappings
        // CreateMap<Candle, CandleDto>();

        // Signal mappings
        CreateMap<Signal, SignalDto>()
            .ForMember(d => d.Ticker, opt => opt.MapFrom(s => s.Instrument != null ? s.Instrument.Ticker : ""))
            .ForMember(d => d.Confidence, opt => opt.MapFrom(s => (int)s.Confidence))
            .ForMember(d => d.EntryPrice, opt => opt.MapFrom(s => CalculateEntryPrice(s)))
            .ForMember(d => d.RiskRewardRatio, opt => opt.MapFrom(s => CalculateRiskReward(s)))
            .ForMember(d => d.GeneratedAtFormattedText, opt => opt.MapFrom(s => s.GeneratedAt.ToString("dd.MM.yyyy HH:mm")))
            .ForMember(d => d.Modules, opt => opt.MapFrom(s => ParseModules(s.Modules)))
            .ForMember(d => d.TechnicalSignal, opt => opt.MapFrom(s => ParseTechnicalSignal(s.Notes)))
            .ForMember(d => d.TechnicalReason, opt => opt.MapFrom(s => ParseTechnicalReason(s.Notes)))
            .ForMember(d => d.FundamentalSignal, opt => opt.MapFrom(s => ParseFundamentalSignal(s.Notes)))
            .ForMember(d => d.FundamentalReason, opt => opt.MapFrom(s => ParseFundamentalReason(s.Notes)))
            .ForMember(d => d.SentimentScore, opt => opt.MapFrom(s => ParseSentimentScore(s.Notes)))
            .ForMember(d => d.SentimentReason, opt => opt.MapFrom(s => ParseSentimentReason(s.Notes)))
            .ForMember(d => d.MlSignal, opt => opt.MapFrom(s => ParseMlSignal(s.Notes)))
            .ForMember(d => d.MlConfidence, opt => opt.MapFrom(s => ParseMlConfidence(s.Notes)));

        // ScreenConfig mappings
        // CreateMap<ScreenConfig, ScreenConfigDto>();
        // CreateMap<CreateScreenConfigDto, ScreenConfig>()
        //     .ForMember(d => d.Id, opt => opt.Ignore());
        // CreateMap<UpdateScreenConfigDto, ScreenConfig>()
        //     .ForMember(d => d.Id, opt => opt.Ignore());

        // ScreenResult mappings
        // CreateMap<ScreenResult, ScreenResultDto>();

        // Alert mappings
        // CreateMap<Alert, AlertDto>();
        // CreateMap<CreateAlertDto, Alert>()
        //     .ForMember(d => d.Id, opt => opt.Ignore());

        // MarketRegime mappings
        // CreateMap<MarketRegime, MarketRegimeDto>();

        // SectorPerformance mappings
        // CreateMap<SectorPerformance, SectorPerformanceDto>();

        // EconomicEvent mappings
        // CreateMap<EconomicEvent, EconomicEventDto>();

        // FundamentalData mappings
        // CreateMap<FundamentalData, FundamentalDataDto>();

        // SentimentScore mappings
        // CreateMap<SentimentScore, SentimentScoreDto>();

        // TechnicalIndicators mappings
        // CreateMap<TechnicalIndicators, TechnicalIndicatorsDto>();
    }

    private static decimal CalculateEntryPrice(Signal signal)
    {
        // Try to parse Entry from Notes first
        if (!string.IsNullOrEmpty(signal.Notes))
        {
            var match = signal.Notes.Split('|').FirstOrDefault(p => p.StartsWith("Entry="));
            if (match != null)
            {
                var value = match.Split('=')[1];
                if (decimal.TryParse(value, out var entry))
                    return entry;
            }
        }

        // Fallback: calculate from SL/TP
        if (signal.StopLoss.HasValue && signal.TakeProfit.HasValue)
        {
            return (signal.StopLoss.Value + signal.TakeProfit.Value) / 2;
        }
        return 0;
    }

    private static decimal CalculateRiskReward(Signal signal)
    {
        if (!signal.StopLoss.HasValue || !signal.TakeProfit.HasValue)
            return 0;

        var entry = CalculateEntryPrice(signal);
        var risk = Math.Abs(entry - signal.StopLoss.Value);
        var reward = Math.Abs(signal.TakeProfit.Value - entry);

        return risk > 0 ? Math.Round(reward / risk, 1) : 0;
    }

    private static string[] ParseModules(string modules)
    {
        return string.IsNullOrEmpty(modules) ? Array.Empty<string>() : modules.Split(',');
    }

    private static SignalDirection? ParseTechnicalSignal(string? notes)
    {
        if (string.IsNullOrEmpty(notes)) return null;
        var match = notes.Split('|').FirstOrDefault(p => p.StartsWith("Technical="));
        if (match == null) return null;

        var value = match.Split('=')[1].Split(' ')[0];
        return value.ToUpper() switch
        {
            "LONG" => SignalDirection.Long,
            "SHORT" => SignalDirection.Short,
            _ => SignalDirection.Neutral
        };
    }

    private static string ParseTechnicalReason(string? notes)
    {
        if (string.IsNullOrEmpty(notes)) return "";
        var match = notes.Split('|').FirstOrDefault(p => p.StartsWith("Technical="));
        if (match == null) return "";

        var parts = match.Split('(', ')');
        return parts.Length > 1 ? parts[1] : "";
    }

    private static string? ParseFundamentalSignal(string? notes)
    {
        if (string.IsNullOrEmpty(notes)) return null;
        var match = notes.Split('|').FirstOrDefault(p => p.StartsWith("Fundamental="));
        if (match == null) return null;

        var value = match.Split('=')[1].Split(' ')[0];
        return value == "N/A" ? null : value;
    }

    private static string ParseFundamentalReason(string? notes)
    {
        if (string.IsNullOrEmpty(notes)) return "";
        var match = notes.Split('|').FirstOrDefault(p => p.StartsWith("Fundamental="));
        if (match == null) return "";

        var parts = match.Split('(', ')');
        return parts.Length > 1 ? parts[1] : "";
    }

    private static decimal? ParseSentimentScore(string? notes)
    {
        if (string.IsNullOrEmpty(notes)) return null;
        var match = notes.Split('|').FirstOrDefault(p => p.StartsWith("Sentiment="));
        if (match == null) return null;

        var value = match.Split('=')[1].Split(' ')[0];
        return decimal.TryParse(value, out var score) ? score : null;
    }

    private static string ParseSentimentReason(string? notes)
    {
        if (string.IsNullOrEmpty(notes)) return "";
        var match = notes.Split('|').FirstOrDefault(p => p.StartsWith("Sentiment="));
        if (match == null) return "";

        var parts = match.Split('(', ')');
        return parts.Length > 1 ? parts[1] : "";
    }

    private static SignalDirection? ParseMlSignal(string? notes)
    {
        if (string.IsNullOrEmpty(notes)) return null;
        var match = notes.Split('|').FirstOrDefault(p => p.StartsWith("ML="));
        if (match == null) return null;

        var value = match.Split('=')[1].Split(' ')[0];
        return value.ToUpper() switch
        {
            "LONG" => SignalDirection.Long,
            "SHORT" => SignalDirection.Short,
            _ => SignalDirection.Neutral
        };
    }

    private static int? ParseMlConfidence(string? notes)
    {
        if (string.IsNullOrEmpty(notes)) return null;
        var match = notes.Split('|').FirstOrDefault(p => p.StartsWith("ML="));
        if (match == null) return null;

        var parts = match.Split('(', ')');
        if (parts.Length > 1)
        {
            var confStr = parts[1].Replace("% confidence", "").Trim();
            return int.TryParse(confStr, out var conf) ? conf : null;
        }
        return null;
    }
}
