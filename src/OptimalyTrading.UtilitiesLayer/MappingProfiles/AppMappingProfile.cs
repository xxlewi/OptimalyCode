using AutoMapper;
using OptimalyTrading.Domain.DTOs;
using OptimalyTrading.Domain.Models;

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
        // CreateMap<Signal, SignalDto>();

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
}
