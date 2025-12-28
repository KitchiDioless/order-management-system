using Client.Implementation;
using Client.Interfaces;
using Models.Models;
using Refit;

namespace GrpcApi.Infrastructure;

public class DatabaseConfigurationLoader
{
    private readonly WebApplicationBuilder _builder;

    public DatabaseConfigurationLoader(WebApplicationBuilder builder)
    {
        _builder = builder;
    }

    public void LoadFromDatabase()
    {
        string baseAddress = GetBaseAddress();
        Console.WriteLine($"[DatabaseConfigurationLoader] Loading configurations from {baseAddress}...");

        Dictionary<string, string> configs = FetchAll(baseAddress);

        if (configs.Count == 0)
        {
            throw new InvalidOperationException(
                $"No configurations loaded from Configuration Service at {baseAddress}. Configuration Service must be available and contain required configurations.");
        }

        Console.WriteLine($"[DatabaseConfigurationLoader] Fetched {configs.Count} configurations from database.");

        var mem = new Dictionary<string, string?>();
        int skippedKafka = 0;
        foreach ((string key, string value) in configs)
        {
            if (key.StartsWith("Kafka:", StringComparison.OrdinalIgnoreCase))
            {
                skippedKafka++;
                continue;
            }

            IConfigurationSection? existingSection = _builder.Configuration.GetSection(key);
            if (!existingSection.Exists() || string.IsNullOrEmpty(existingSection.Value))
            {
                mem[key] = value;
                Console.WriteLine($"[DatabaseConfigurationLoader] Loaded configuration: {key}");
            }
        }

        if (mem.Count > 0)
        {
            _builder.Configuration.AddInMemoryCollection(mem);
            Console.WriteLine(
                $"[DatabaseConfigurationLoader] Successfully loaded {mem.Count} configurations from database (skipped {skippedKafka} Kafka configurations).");
        }
        else
        {
            Console.WriteLine(
                "[DatabaseConfigurationLoader] Warning: No new configurations were added (all were skipped or already exist in appsettings.json).");
        }
    }

    private Dictionary<string, string> FetchAll(string baseAddress)
    {
        var all = new Dictionary<string, string>();

        using var httpClient = new HttpClient
        {
            BaseAddress = new Uri(baseAddress),
            Timeout = TimeSpan.FromSeconds(15),
        };

        IConfigurationsApiRefit configurationsApi = RestService.For<IConfigurationsApiRefit>(httpClient);
        var client = new RefitConfigurationClient(configurationsApi);

        const int pageSize = 100;
        try
        {
            Task.Run(async () =>
                {
                    await foreach (ConfigurationItemDto item in client.GetAllAsync(pageSize, CancellationToken.None))
                    {
                        all[item.Key] = item.Value;
                    }
                })
                .Wait(TimeSpan.FromSeconds(20));
        }
        catch (AggregateException ex)
        {
            Exception? innerEx = ex.InnerException ?? ex;
            if (innerEx is HttpRequestException httpEx)
            {
                throw new HttpRequestException(
                    $"Failed to connect to Configuration Service at {baseAddress}. Please ensure the service is running. Error: {httpEx.Message}",
                    httpEx);
            }

            throw new Exception(
                $"Failed to load configurations from Configuration Service at {baseAddress}. Error: {innerEx.Message}",
                innerEx);
        }
        catch (Exception ex)
        {
            throw new Exception(
                $"Failed to load configurations from Configuration Service at {baseAddress}. Error: {ex.Message}",
                ex);
        }

        return all;
    }

    private string GetBaseAddress()
    {
        return _builder.Configuration["ConfigurationService:BaseAddress"]
               ?? throw new InvalidOperationException(
                   "Missing ConfigurationService:BaseAddress");
    }
}