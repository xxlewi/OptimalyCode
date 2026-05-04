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
        services.AddScoped<IV2DevWalletRepository, V2DevWalletRepository>();

        // Solana RPC: konfigurovatelná URL přes appsettings.json (Solana:RpcUrl).
        // Pokud null/empty → public mainnet.
        services.Configure<SolanaOptions>(configuration.GetSection(SolanaOptions.SectionName));
        services.AddSingleton<IRpcClient>(sp =>
        {
            var opts = configuration.GetSection(SolanaOptions.SectionName).Get<SolanaOptions>();
            return string.IsNullOrWhiteSpace(opts?.RpcUrl)
                ? ClientFactory.GetClient(Cluster.MainNet)
                : ClientFactory.GetClient(opts.RpcUrl);
        });
        services.AddSingleton<ISolanaTokenQuery, SolnetTokenQuery>();
        services.AddSingleton<ISolanaWalletQuery, SolnetWalletQuery>();
        services.AddScoped<IV1SecurityCheckService, V1SecurityCheckService>();
        services.AddScoped<IV2DevWalletService, V2DevWalletService>();

        // V1 pipeline: queue (singleton) + worker (samostatny background service).
        services.AddSingleton<V1SecurityCheckQueue>();
        services.AddSingleton<IV1SecurityCheckQueue>(sp => sp.GetRequiredService<V1SecurityCheckQueue>());
        services.AddHostedService<V1SecurityCheckWorker>();

        // V2 pipeline: queue + worker + dev wallet cache.
        services.AddSingleton<DevWalletCache>();
        services.AddSingleton<V2DevWalletQueue>();
        services.AddSingleton<IV2DevWalletQueue>(sp => sp.GetRequiredService<V2DevWalletQueue>());
        services.AddHostedService<V2DevWalletWorker>();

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
