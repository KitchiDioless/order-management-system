using Configurations.Configurations;
using Microsoft.Extensions.Hosting;

namespace ProductService.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IHostBuilder AddCustomConfiguration(
        this IHostBuilder hostBuilder,
        Action<ConfigurationSyncOptions>? configureOptions = null)
    {
        return hostBuilder
            .ConfigureAppConfiguration((context, config) => { config.AddCustomConfigurationSource(); })
            .ConfigureServices((context, services) =>
            {
                services.AddCustomConfigurationServices(configureOptions: configureOptions ?? (options =>
                {
                    options.UpdateInterval = TimeSpan.FromSeconds(10);
                    options.PageSize = 100;
                }));
            });
    }
}