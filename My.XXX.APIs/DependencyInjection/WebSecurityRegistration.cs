using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.IO;

namespace My.XXX.APIs.DependencyInjection;

public static class WebSecurityRegistration
{
    public static void AddWebSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDataProtection()
            .SetApplicationName(configuration["DataProtection:ApplicationName"] ?? "XXX")
            .SetDefaultKeyLifetime(TimeSpan.FromDays(configuration.GetValue("DataProtection:KeyLifetimeDays", 90)))
            .PersistKeysToFileSystem(new DirectoryInfo(configuration["DataProtection:KeyPath"] ?? Path.Combine(AppContext.BaseDirectory, "keys")))
            .ProtectKeysWithAES();
    }
}
