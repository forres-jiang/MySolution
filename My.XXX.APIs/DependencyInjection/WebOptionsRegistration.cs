using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using My.XXX.Infrastructure.Security;
using My.XXX.APIs.Configurations;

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