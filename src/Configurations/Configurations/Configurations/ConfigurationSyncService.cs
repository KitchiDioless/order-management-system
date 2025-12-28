using Client.Interfaces;
using Microsoft.Extensions.Options;
using Models.Models;

namespace Configurations.Configurations;

public class ConfigurationSyncService : IDisposable
{
    private readonly IConfigurationExportClient _client;
    private readonly ConfigurationSyncOptions _options;
    private readonly CustomConfigurationProvider _provider;
    private bool _onStart;

    public ConfigurationSyncService(
        IConfigurationExportClient client,
        CustomConfigurationProvider provider,
        IOptions<ConfigurationSyncOptions> options)
    {
        _client = client;
        _provider = provider;
        _options = options.Value;
    }

    public async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await LoadConfigurationsAsync(stoppingToken);

        var timer = new PeriodicTimer(_options.UpdateInterval);
        _onStart = true;

        while (_onStart && await timer.WaitForNextTickAsync(stoppingToken))
        {
            await LoadConfigurationsAsync(stoppingToken);
        }
    }

    public void Dispose()
    {
        _onStart = false;
        GC.SuppressFinalize(this);
    }

    private async Task LoadConfigurationsAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var all = new Dictionary<string, string>();
        await foreach (ConfigurationItemDto item in _client.GetAllAsync(_options.PageSize, cancellationToken))
        {
            all[item.Key] = item.Value;
        }

        _provider.ApplyConfigurations(all);
    }
}