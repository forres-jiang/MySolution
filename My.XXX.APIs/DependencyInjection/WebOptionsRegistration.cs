using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using My.XXX.APIs.Configurations;
using My.XXX.Infrastructure.Security;

namespace My.XXX.APIs.DependencyInjection;

public static class WebOptionsRegistration
{
    public static void AddConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(new AesEncryptionKey(configuration["APP_ENCRYPTION_KEY"] ?? ""));

        //ConnStrings
        services.Configure<ConnectionStrings>(configuration.GetSection("ConnectionStrings"));
    }
}
