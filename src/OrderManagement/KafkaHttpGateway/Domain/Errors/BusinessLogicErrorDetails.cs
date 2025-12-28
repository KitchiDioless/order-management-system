namespace KafkaHttpGateway.Domain.Errors;

public class BusinessLogicErrorDetails : ErrorDetails
{
    public string Reason { get; set; } = string.Empty;
}