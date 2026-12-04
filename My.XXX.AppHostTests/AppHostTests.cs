using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace My.XXX.AppHostTests;

[TestClass]
public class AppHostTests(TestContext testContext)
{
    [TestMethod]
    public async Task ApiBecomesReadyAfterDatabaseMigration()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        var token = timeout.Token;
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects._07My_XXX_AppHost>(
            cancellationToken: token);
        builder.Configuration["Parameters:encryption-key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        // 测试密钥每次生成，密钥环必须与开发环境隔离。
        var keyPath = Path.Combine(testContext.TestRunDirectory
            ?? throw new InvalidOperationException("测试结果目录不可用。"), "keys", Guid.NewGuid().ToString("N"));
        await using var app = await builder.BuildAsync(token);
        var api = app.Services.GetRequiredService<DistributedApplicationModel>().Resources
            .Single(resource => resource.Name == "api");
        api.Annotations.Add(new EnvironmentCallbackAnnotation("DataProtection__KeyPath", () => keyPath));

        await app.StartAsync(token);
        var migration = await app.ResourceNotifications.WaitForResourceAsync(
            "migrations", update => update.Snapshot.ExitCode.HasValue, token);
        Assert.AreEqual(0, migration.Snapshot.ExitCode);
        await app.ResourceNotifications.WaitForResourceHealthyAsync("api", token);

        using var client = app.CreateHttpClient("api", "http");
        using var response = await client.GetAsync("/ready", token);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        using var menus = await client.PostAsync("/api/Menu/Tree", null, token);
        Assert.AreEqual(HttpStatusCode.OK, menus.StatusCode);
        Assert.IsTrue(Directory.Exists(keyPath) && Directory.EnumerateFiles(keyPath, "key-*.xml").Any(),
            "API 应将测试生成的数据保护密钥写入独立目录。");
    }
}
