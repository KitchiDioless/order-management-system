namespace KafkaHttpGateway.Domain.Errors;

public class NotFoundErrorDetails : ErrorDetails
{
    public string ResourceType { get; set; } = string.Empty;

    public string ResourceId { get; set; } = string.Empty;
}