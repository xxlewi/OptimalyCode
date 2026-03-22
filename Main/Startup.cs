namespace Main;

using Microsoft.Extensions.DependencyInjection;
using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.ServiceLayer.Mock;

public class Startup
{
    public void ConfigureServices(IServiceCollection services)
    {
        // DEMO PHASE: Mock services - replace with real implementations later
        services.AddScoped<IMarketDataService, MockMarketDataService>();
        services.AddScoped<ITechnicalAnalysisService, MockTechnicalAnalysisService>();
        services.AddScoped<IFundamentalService, MockFundamentalService>();
        // Demo phase - mock screen service, reálnou implementaci přidat později
        services.AddScoped<IScreenService, MockScreenService>();
        services.AddScoped<ISignalService, MockSignalService>();
        services.AddScoped<IAlertService, MockAlertService>();
        services.AddScoped<IMarketRegimeService, MockMarketRegimeService>();
        services.AddScoped<IEconomicCalendarService, MockEconomicCalendarService>();
        services.AddScoped<ISentimentService, MockSentimentService>();
        services.AddScoped<ICorrelationService, MockCorrelationService>();
    }

    public void Configure(IApplicationBuilder app)
    {
        // Konfigurace middleware bude v Program.cs
    }
}