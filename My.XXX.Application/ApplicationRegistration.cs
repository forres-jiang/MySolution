using Microsoft.Extensions.DependencyInjection;
using My.XXX.Application.Registration;

namespace My.XXX.Application;

public static class ApplicationRegistration
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddAccessControlUseCases();
        return services;
    }
}
