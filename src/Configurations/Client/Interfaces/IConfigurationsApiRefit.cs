using Models.Models;
using Refit;

namespace Client.Interfaces;

public interface IConfigurationsApiRefit
{
    [Get("/configurations")]
    Task<QueryConfigurationsResponse> QueryAsync([AliasAs("pageSize")] int pageSize, [AliasAs("pageToken")] string? pageToken = null, CancellationToken cancellationToken = default);
}
