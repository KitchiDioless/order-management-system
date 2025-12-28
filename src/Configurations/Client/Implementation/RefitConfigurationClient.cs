using Client.Interfaces;
using Models.Models;
using System.Runtime.CompilerServices;

namespace Client.Implementation;

public class RefitConfigurationClient : IConfigurationExportClient
{
    private readonly IConfigurationsApiRefit _configurationsApiRefit;

    public RefitConfigurationClient(IConfigurationsApiRefit configsApiRefit)
    {
        _configurationsApiRefit = configsApiRefit;
    }

    public async IAsyncEnumerable<ConfigurationItemDto> GetAllAsync(int pageSize, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize);

        List<ConfigurationItemDto> result = await GetResponse(pageSize, cancellationToken);

        foreach (ConfigurationItemDto item in result)
        {
            yield return item;
        }
    }

    private async Task<List<ConfigurationItemDto>> GetResponse(int pageSize, CancellationToken cancellationToken)
    {
        var result = new List<ConfigurationItemDto>();
        string? pageToken = null;

        while (true)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            QueryConfigurationsResponse page = await _configurationsApiRefit.QueryAsync(pageSize, pageToken, cancellationToken);
            result.AddRange(page.Items);
            pageToken = page.PageToken;

            if (pageToken == null)
            {
                break;
            }
        }

        return result;
    }
}
