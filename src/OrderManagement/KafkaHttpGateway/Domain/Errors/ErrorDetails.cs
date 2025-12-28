namespace KafkaHttpGateway.Domain.Errors;

public abstract class ErrorDetails
{
    public string ErrorCode { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}