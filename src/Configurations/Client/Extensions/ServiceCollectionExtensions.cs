using Client.Implementation;
using Client.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace Client.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddManualConfigurationsExportClient(this IServiceCollection services, string clientName, string baseAddress)
    {
        services.AddHttpClient(clientName, client => client.BaseAddress = new Uri(baseAddress));
        services.AddSingleton<IConfigurationExportClient>(sp =>
                new ManualConfigurationClient(sp.GetRequiredService<IHttpClientFactory>()));

        return services;
    }
}
