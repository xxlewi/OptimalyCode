using AutoMapper;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.UtilitiesLayer.MappingProfiles;

public class AppMappingProfile : Profile
{
    public AppMappingProfile()
    {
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
