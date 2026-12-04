using My.XXX.APIs;
using My.XXX.Application.Menus;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace My.XXX.IntegrationTests;

[TestClass]
public sealed class RegistrationTests
{
    [TestMethod]
    public async Task MenuApiAcceptsAnonymousRequests()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "MySolution.sln"))) root = root.Parent;
        Assert.IsNotNull(root);
        var encryptionKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        await using var app = Program.CreateApplication(new[] { "--contentRoot", Path.Combine(root.FullName, "My.XXX.APIs"), "--environment", "Development" }, builder =>
        {
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Configuration.Sources.Clear();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["APP_ENCRYPTION_KEY"] = encryptionKey,
                ["DatabaseProviders:Default"] = "PostgreSQL",
                ["ConnectionStrings:Default"] = "Host=127.0.0.1;Port=1;Database=test;Username=test;Timeout=1",
                ["DataProtection:KeyPath"] = Path.Combine(root.FullName, ".test-artifacts", "registration-keys")
            });
            builder.Host.UseDefaultServiceProvider(options => { options.ValidateOnBuild = true; options.ValidateScopes = true; });
        });
        await using var scope = app.Services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        foreach (var service in new[] { typeof(MenuCommandService), typeof(MenuQueryService) })
            Assert.IsNotNull(provider.GetRequiredService(service));
        foreach (var controller in typeof(Program).Assembly.GetExportedTypes().Where(type => !type.IsAbstract && typeof(ControllerBase).IsAssignableFrom(type)))
            Assert.IsNotNull(ActivatorUtilities.CreateInstance(provider, controller));

        await app.StartAsync();
        try
        {
            var addresses = provider.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>();
            Assert.IsNotNull(addresses);
            using var client = new HttpClient { BaseAddress = new Uri(addresses.Addresses.Single()) };
            using var response = await client.PostAsJsonAsync("/api/Menu/add", new { });
            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            using var removed = await client.PostAsync("/api/User/RefreshToken", null);
            Assert.AreEqual(HttpStatusCode.NotFound, removed.StatusCode);
        }
        finally
        {
            await app.StopAsync();
        }
    }
}
