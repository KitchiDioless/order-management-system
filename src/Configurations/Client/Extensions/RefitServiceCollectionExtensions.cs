using Client.Implementation;
using Client.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace Client.Extensions;

public static class RefitServiceCollectionExtensions
{
    public static IServiceCollection AddConfigurationsExporterRefit(this IServiceCollection services, string baseAddress)
    {
        services.AddRefitClient<IConfigurationsApiRefit>()
                .ConfigureHttpClient(client => client.BaseAddress = new Uri(baseAddress));

        services.AddSingleton<IConfigurationExportClient, RefitConfigurationClient>();

        return services;
    }
}
