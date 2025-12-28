namespace Configurations.Configurations;

public class ConfigurationSyncOptions
{
    public TimeSpan UpdateInterval { get; set; } = TimeSpan.FromSeconds(10);

    public int PageSize { get; set; } = 100;
}
