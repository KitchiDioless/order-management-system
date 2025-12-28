using Models.Models;

namespace Client.Interfaces;

public interface IConfigurationExportClient
{
    IAsyncEnumerable<ConfigurationItemDto> GetAllAsync(int pageSize, CancellationToken cancellationToken = default);
}