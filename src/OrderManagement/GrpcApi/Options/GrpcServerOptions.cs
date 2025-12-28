namespace GrpcApi.Options;

public class GrpcServerOptions
{
    public static string SectionName => "GrpcServer";

    public string ListenAddress { get; set; } = "http://localhost:5001";

    public bool EnableDetailedErrors { get; set; }
}
