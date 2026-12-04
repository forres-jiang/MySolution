using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using My.XXX.APIs.Configurations;
using My.XXX.Infrastructure.Security;
using My.XXX.Persistence;
using System;

namespace My.XXX.APIs.DependencyInjection;

public static class StorageRegistration
{
    public static string ResolveConnectionString(string? value, string name, string? encodedKey = null, bool encrypted = false)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"Configure the {name} connection string through a secret provider.");
        }

        if (encrypted)
        {
            return AESHelper.Decrypt(value, encodedKey);
        }

        return value;
    }

    public static void AddDBs(this IServiceCollection services, IConfiguration configuration)
    {
        var defaultProvider = DatabaseConfiguration.ParseProvider(configuration["DatabaseProviders:Default"]);
        var connStrings = configuration.GetSection("ConnectionStrings").Get<ConnectionStrings>();

        //DB
        var defaultConnection = ResolveConnectionString(connStrings?.Default, "Default", configuration["APP_ENCRYPTION_KEY"],
            configuration.GetValue<bool>("DatabaseEncryption:Default"));
        services.AddPersistenceDatabases(defaultConnection, defaultProvider);
        services.AddPersistenceHealthChecks(defaultConnection, defaultProvider);

    }
}
