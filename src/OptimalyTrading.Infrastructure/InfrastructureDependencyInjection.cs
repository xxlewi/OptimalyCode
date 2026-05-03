using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Infrastructure.Mock;

namespace OptimalyTrading.Infrastructure;

public static class InfrastructureDependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<MockPipelineDataService>();
        services.AddSingleton<IPipelineDataService>(sp => sp.GetRequiredService<MockPipelineDataService>());
        services.AddHostedService(sp => sp.GetRequiredService<MockPipelineDataService>());

        services.AddSingleton<IBankrollService, MockBankrollService>();

        return services;
    }
}
