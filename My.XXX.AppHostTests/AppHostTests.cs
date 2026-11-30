using System;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Aspire.Hosting.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace My.XXX.AppHostTests;

[TestClass]
public class AppHostTests
{
    [TestMethod]
    public async Task ApiBecomesReadyAfterDatabaseMigration()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        var token = timeout.Token;
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects._07My_XXX_AppHost>(
            cancellationToken: token);
        builder.Configuration["Parameters:jwt-secret"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        builder.Configuration["Parameters:encryption-key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        await using var app = await builder.BuildAsync(token);
        await app.StartAsync(token);
        var migration = await app.ResourceNotifications.WaitForResourceAsync(
            "migrations", update => update.Snapshot.ExitCode.HasValue, token);
        Assert.AreEqual(0, migration.Snapshot.ExitCode);
        await app.ResourceNotifications.WaitForResourceHealthyAsync("api", token);

        using var client = app.CreateHttpClient("api", "http");
        using var response = await client.GetAsync("/ready", token);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }
}