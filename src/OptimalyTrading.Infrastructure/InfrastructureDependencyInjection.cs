using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Infrastructure.Mock;
using OptimalyTrading.Infrastructure.Persistence;
using OptimalyTrading.Infrastructure.PumpPortal;
using OptimalyTrading.Infrastructure.Solana;
using Solnet.Rpc;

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
        services.AddScoped<IV1SecurityCheckRepository, V1SecurityCheckRepository>();

        // Solana RPC: public mainnet endpoint. Pro produkci preferovat Helius (vyšší limit).
        services.AddSingleton<IRpcClient>(_ =>
            ClientFactory.GetClient(Cluster.MainNet));
        services.AddScoped<IV1SecurityCheckService, V1SecurityCheckService>();

        services.AddSingleton<V1SecurityCheckBackgroundService>();
        services.AddSingleton<IV1SecurityCheckQueue>(sp => sp.GetRequiredService<V1SecurityCheckBackgroundService>());
        services.AddHostedService(sp => sp.GetRequiredService<V1SecurityCheckBackgroundService>());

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
