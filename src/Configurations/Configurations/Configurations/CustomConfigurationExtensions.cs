using Client.Implementation;
using Client.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace Configurations.Configurations;

public static class CustomConfigurationExtensions
{
    public static IConfigurationBuilder AddCustomConfigurationSource(
        this IConfigurationBuilder builder)
    {
        builder.Add(new CustomConfigurationSource());
        return builder;
    }

    public static IServiceCollection AddCustomConfigurationServices(
        this IServiceCollection services,
        Action<ConfigurationSyncOptions>? configureOptions = null)
    {
        services.AddSingleton<CustomConfigurationProvider>();
        services.Configure(configureOptions ?? (o => { }));
        services.AddSingleton<ConfigurationSyncService>();

        services.AddRefitClient<IConfigurationsApiRefit>()
            .ConfigureHttpClient(c => c.BaseAddress = new Uri("http://localhost:8080"));

        services.AddScoped<IConfigurationExportClient, RefitConfigurationClient>();

        return services;
    }
}
