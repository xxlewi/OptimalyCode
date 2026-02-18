using Microsoft.Extensions.DependencyInjection;
using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.ServiceLayer.Mock;

namespace OptimalyTrading.ServiceLayer.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddMockServices(this IServiceCollection services)
    {
        services.AddScoped<IMarketDataService, MockMarketDataService>();
        services.AddScoped<ITechnicalAnalysisService, MockTechnicalAnalysisService>();
        services.AddScoped<IFundamentalService, MockFundamentalService>();
        services.AddScoped<IScreenService, MockScreenService>();
        services.AddScoped<ISignalService, MockSignalService>();
        services.AddSingleton<IAlertService, MockAlertService>();
        services.AddScoped<IMarketRegimeService, MockMarketRegimeService>();
        services.AddScoped<IEconomicCalendarService, MockEconomicCalendarService>();
        services.AddScoped<ISentimentService, MockSentimentService>();
        services.AddScoped<ICorrelationService, MockCorrelationService>();

        return services;
    }
}
