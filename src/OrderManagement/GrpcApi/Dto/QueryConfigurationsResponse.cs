namespace GrpcApi.Dto;

public record QueryConfigurationsResponse(IEnumerable<ConfigurationItemDto> Items, string? PageToken);