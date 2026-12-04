using My.XXX.Application.Menus;
using My.XXX.Application.Menus.Mapping;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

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
