using Client.Interfaces;
using Models.Models;
using System.Runtime.CompilerServices;

namespace Client.Implementation;

public class ManualConfigurationClient : IConfigurationExportClient
{
    private readonly IHttpClientFactory _clientFactory;

    public ManualConfigurationClient(IHttpClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public async IAsyncEnumerable<ConfigurationItemDto> GetAllAsync(
        int pageSize,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (pageSize == 0)
            throw new ArgumentNullException(nameof(pageSize));

        HttpClient client = _clientFactory.CreateClient();

        IList<ConfigurationItemDto> result = await GetResponse(client, pageSize, cancellationToken);
        foreach (ConfigurationItemDto item in result)
        {
            yield return item;
        }
    }

    private Uri BuildUriWithQueryParams(HttpClient client, int pageSize, string? pageToken)
    {
        var uriBuilder = new UriBuilder(client.BaseAddress ?? new Uri("http://localhost"))
        {
            Path = "configurations",
        };

        string query = $"pageSize={pageSize}";
        if (!string.IsNullOrEmpty(pageToken))
        {
            query += $"&pageToken={Uri.EscapeDataString(pageToken)}";
        }

        return uriBuilder.Uri;
    }

    private async Task<IList<ConfigurationItemDto>> GetResponse(
        HttpClient client,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var result = new List<ConfigurationItemDto>();

        string? pageToken = null;
        while (true)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            Uri uri = BuildUriWithQueryParams(client, pageSize, pageToken);

            using HttpResponseMessage response = await client.GetAsync(uri, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);

            QueryConfigurationsResponse? page = await response.Content.ReadAsJsonAsync<QueryConfigurationsResponse?>();

            if (page is null)
            {
                throw new InvalidOperationException("Failed to deserialize response");
            }

            result.AddRange(page.Items);
            pageToken = page.PageToken;

            if (string.IsNullOrEmpty(pageToken))
            {
                break;
            }
        }

        return result;
    }
}