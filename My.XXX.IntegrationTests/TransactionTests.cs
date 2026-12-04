using My.XXX.Application.AccessControl.Ports;
using My.XXX.Domain.Menus.Models;
using My.XXX.Persistence;
using My.XXX.Persistence.Migrations;
using My.XXX.Persistence.PersistenceModels;
using My.XXX.Persistence.Repositories;
using FluentResults;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

[assembly: DoNotParallelize]

namespace My.XXX.IntegrationTests;

[TestClass]
public sealed class TransactionTests
{
    private static PostgresFixture? database;
    private static PostgresFixture Database => database ?? throw new InvalidOperationException("测试数据库尚未初始化。");

    [ClassInitialize]
    public static async Task Start(TestContext context) => database = await PostgresFixture.Start();

    [ClassCleanup]
    public static async Task Stop()
    {
        if (database != null)
        {
            await database.DisposeAsync();
            database = null;
        }
    }

    [TestMethod]
    public async Task MenuWriteInsertsOneRow()
    {
        using var db = Database.Open();
        var result = await db.ExecuteMenus(async session =>
            Result.OkIf(await session.Insert(Menu(Guid.NewGuid().ToString())) == 1, "insert failed"));
        Assert.IsTrue(result.IsSuccess);
    }

    [TestMethod]
    public async Task MigrationsAreRepeatableAndVerified()
    {
        await MigrationRunner.ApplyAsync(Database.ConnectionString, DatabaseProvider.PostgreSQL);
        await MigrationRunner.VerifyAsync(Database.ConnectionString, DatabaseProvider.PostgreSQL);
        using var db = Database.Open();
        var tableExists = await db.ExecuteAsync<bool>("SELECT to_regclass('public.\"MenuWriteLock\"') IS NOT NULL");
        Assert.IsFalse(tableExists);
    }

    private static MenuState Menu(string name) => new()
    {
        DisplayName = name,
        CreatedBy = "test",
        UpdatedBy = "test",
        CreatedAt = DateTime.Now,
        UpdatedAt = DateTime.Now
    };
}
