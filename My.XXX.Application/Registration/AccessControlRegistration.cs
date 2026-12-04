using Microsoft.Extensions.DependencyInjection;
using My.XXX.Application.Menus;
using My.XXX.Application.Menus.Mapping;

namespace My.XXX.Application.Registration;

internal static class AccessControlRegistration
{
    internal static void AddAccessControlUseCases(this IServiceCollection services)
    {
        services.AddSingleton<ApplicationMapper>();
        services.AddScoped<MenuCommandService>();
        services.AddScoped<MenuQueryService>();
    }
}
