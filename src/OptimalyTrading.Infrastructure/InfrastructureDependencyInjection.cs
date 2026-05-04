using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Infrastructure.Mock;
using OptimalyTrading.Infrastructure.Persistence;
using OptimalyTrading.Infrastructure.PumpPortal;

namespace OptimalyTrading.Infrastructure;

public static class InfrastructureDependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres není nakonfigurovaný.");

        services.AddDbContext<TradingDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsHistoryTable("__ef_migrations_history");
            }));

        services.AddScoped<IPumpPortalEventRepository, PumpPortalEventRepository>();

        services.AddSingleton<MockPipelineDataService>();
        services.AddSingleton<IPipelineDataService>(sp => sp.GetRequiredService<MockPipelineDataService>());
        services.AddHostedService(sp => sp.GetRequiredService<MockPipelineDataService>());

        services.AddSingleton<IBankrollService, MockBankrollService>();

        services.AddSingleton<PumpPortalClient>();
        services.AddSingleton<IPumpPortalClient>(sp => sp.GetRequiredService<PumpPortalClient>());
        services.AddHostedService(sp => sp.GetRequiredService<PumpPortalClient>());

        return services;
    }
}
