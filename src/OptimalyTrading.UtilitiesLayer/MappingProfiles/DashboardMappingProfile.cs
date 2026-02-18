using AutoMapper;
using OptimalyTrading.Domain.Models;
using OptimalyTrading.DTO;

namespace OptimalyTrading.UtilitiesLayer.MappingProfiles;

public class DashboardMappingProfile : Profile
{
    public DashboardMappingProfile()
    {
        CreateMap<MarketRegime, MarketRegimeDto>()
            .ForMember(d => d.VIXChange, opt => opt.Ignore())
            .ForMember(d => d.SPY, opt => opt.Ignore())
            .ForMember(d => d.DXY, opt => opt.MapFrom(src => src.DXYValue))
            .ForMember(d => d.DXYChange, opt => opt.Ignore());

        CreateMap<Alert, AlertDto>()
            .ForMember(d => d.Title, opt => opt.MapFrom(src => src.Message))
            .ForMember(d => d.IsRead, opt => opt.MapFrom(src => src.Status != "new"))
            .ForMember(d => d.RelatedTicker, opt => opt.MapFrom(src => src.Instrument != null ? src.Instrument.Ticker : null));

        CreateMap<Signal, SignalDto>()
            .ForMember(d => d.Ticker, opt => opt.MapFrom(src => src.Instrument != null ? src.Instrument.Ticker : ""))
            .ForMember(d => d.Confidence, opt => opt.MapFrom(src => (int)src.Confidence))
            .ForMember(d => d.EntryPrice, opt => opt.Ignore())
            .ForMember(d => d.StopLoss, opt => opt.MapFrom(src => src.StopLoss ?? 0m))
            .ForMember(d => d.TakeProfit, opt => opt.MapFrom(src => src.TakeProfit ?? 0m))
            .ForMember(d => d.RiskRewardRatio, opt => opt.MapFrom(src => CalculateRR(src)))
            .ForMember(d => d.Modules, opt => opt.MapFrom(src => ParseModules(src.Modules)));

        CreateMap<SectorPerformance, SectorPerformanceDto>()
            .ForMember(d => d.Ticker, opt => opt.MapFrom(src => src.ETFTicker))
            .ForMember(d => d.Name, opt => opt.MapFrom(src => src.SectorName))
            .ForMember(d => d.Change, opt => opt.MapFrom(src => src.ChangePercent));

        CreateMap<EconomicEvent, EconomicEventDto>()
            .ForMember(d => d.EventDateTime, opt => opt.MapFrom(src => src.EventDateTime))
            .ForMember(d => d.Impact, opt => opt.Ignore())
            .ForMember(d => d.AffectedMarkets, opt => opt.Ignore());
    }

    private static decimal CalculateRR(Signal signal)
    {
        if (signal.StopLoss == null || signal.TakeProfit == null)
            return 0m;

        var entryPrice = signal.StopLoss.Value; // fallback - mock services set EntryPrice separately
        var slDistance = Math.Abs(entryPrice - signal.StopLoss.Value);
        var tpDistance = Math.Abs(signal.TakeProfit.Value - entryPrice);

        if (slDistance == 0m)
            return 0m;

        return tpDistance / slDistance;
    }

    private static string[] ParseModules(string modules)
    {
        if (string.IsNullOrWhiteSpace(modules))
            return Array.Empty<string>();

        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<string[]>(modules) ?? Array.Empty<string>();
        }
        catch
        {
            return Array.Empty<string>();
        }
    }
}
