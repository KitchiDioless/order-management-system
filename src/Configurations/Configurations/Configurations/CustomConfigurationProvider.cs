using Microsoft.Extensions.Configuration;

namespace Configurations.Configurations;

public class CustomConfigurationProvider : ConfigurationProvider
{
    private readonly object _sync = new();

    private bool _initialLoadCompleted = false;

    public DateTimeOffset LastConfigurationChangeTime { get; private set; } = DateTimeOffset.MinValue;

    public void ApplyConfigurations(IDictionary<string, string> newConfigs)
    {
        lock (_sync)
        {
            if (!_initialLoadCompleted)
            {
                _initialLoadCompleted = true;
            }

            bool changed = IsConfigChanged(newConfigs);

            if (!changed)
            {
                return;
            }

            var next = new Dictionary<string, string?>();
            foreach (KeyValuePair<string, string> kv in newConfigs)
            {
                next[kv.Key] = kv.Value;
            }

            Data = next;
            OnReload();
            LastConfigurationChangeTime = DateTimeOffset.UtcNow;
        }
    }

    public override void Load()
    {
        Data = new Dictionary<string, string?>();
    }

    private bool IsConfigChanged(IDictionary<string, string> newConfigs)
    {
        if (Data.Count != newConfigs.Count)
        {
            return true;
        }

        foreach (KeyValuePair<string, string> kv in newConfigs)
        {
            if (!Data.TryGetValue(kv.Key, out string? existing) || existing != kv.Value)
            {
                return true;
            }
        }

        return false;
    }
}