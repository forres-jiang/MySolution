using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using My.XXX.ServiceDefaults;
using System.Linq;
using System.Net;
using System.Net.Http;
using My.XXX.Application.Authorization.Ports;
using My.XXX.Infrastructure;
using My.XXX.Infrastructure.Caching;
using My.XXX.Infrastructure.Health;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using StackExchange.Redis;
using System;
using System.Reflection;
using System.Threading.Tasks;

namespace My.XXX.IntegrationTests;

[TestClass]
public sealed class OptionalDependencyTests
{
    [TestMethod]
    public async Task RedisFailureDegradesDiagnosticsWithoutFailingReadiness()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.AddServiceDefaults();
        builder.Services.AddSingleton(DispatchProxy.Create<IConnectionMultiplexer, UnavailableRedisConnection>());
        var databaseStatus = HealthCheckResult.Healthy();
        builder.Services.AddHealthChecks().AddCheck("database", () => databaseStatus, tags: ["ready"]);
        builder.Services.AddRedisHealthChecks();
        await using var app = builder.Build();
        app.MapDefaultEndpoints();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        Assert.AreEqual("Healthy", await client.GetStringAsync("/ready"));
        Assert.AreEqual("Degraded", await client.GetStringAsync("/health"));

        databaseStatus = HealthCheckResult.Unhealthy();
        using var readiness = await client.GetAsync("/ready");
        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, readiness.StatusCode);
        Assert.AreEqual("Healthy", await client.GetStringAsync("/healthy"));
        Assert.AreEqual("Healthy", await client.GetStringAsync("/alive"));
    }

    [TestMethod]
    public void DisabledCachingDoesNotCreateRedisConnectionsEvenWhenConfigured()
    {
        var services = new ServiceCollection();
        Assert.IsFalse(services.AddPermissionCaching("localhost:6379", enabled: false));
        using var provider = services.BuildServiceProvider();
        Assert.IsNull(provider.GetService<IConnectionMultiplexer>());
        Assert.IsInstanceOfType<NullPermissionCache>(provider.GetRequiredService<IPermissionCache>());
    }

    public class UnavailableRedisConnection : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
            throw new TimeoutException("模拟 Redis 连接超时。");
    }
}
