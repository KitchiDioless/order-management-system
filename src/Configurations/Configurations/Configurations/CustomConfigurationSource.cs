using Microsoft.Extensions.Configuration;

namespace Configurations.Configurations;

public class CustomConfigurationSource : IConfigurationSource
{
    public IConfigurationProvider Build(IConfigurationBuilder builder)
    {
        var provider = new CustomConfigurationProvider();
        return provider;
    }
}