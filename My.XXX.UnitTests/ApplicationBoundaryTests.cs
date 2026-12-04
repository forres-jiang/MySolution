using My.XXX.Application.Abstractions.Ports;
using My.XXX.Application.AccessControl.Ports;
using My.XXX.Application.Menus;
using My.XXX.Domain.Authentication.Models;
using FluentResults;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace My.XXX.UnitTests;

[TestClass]
public sealed class ApplicationBoundaryTests
{
    [TestMethod]
    public async Task InvalidRequestsDoNotOpenTransactions()
    {
        var transaction = new Transaction();
        var menu = new MenuCommandService(transaction, new CurrentUserStub());
        Assert.IsTrue((await menu.Add(null!)).IsFailed);
        Assert.IsTrue((await menu.Update(new() { Id = 1, ClearFields = new() { "Id" } })).IsFailed);
        Assert.IsNull(transaction.Scope);
    }

    [TestMethod]
    public async Task UseCasesSelectOnlyTheirRequiredWriteCapabilities()
    {
        var transaction = new Transaction();
        var menu = new MenuCommandService(transaction, new CurrentUserStub());
        await menu.Remove(new() { 1 });
        Assert.AreEqual("menus", transaction.Scope);
    }

    private sealed class CurrentUserStub : ICurrentUser { public UserIdentity User { get; } = new() { UserId = "test" }; }

    private sealed class Transaction : IMenuTransaction
    {
        public string? Scope;
        private Task<Result> Select(string scope) { Scope = scope; return Task.FromResult(Result.Ok()); }
        public Task<Result> ExecuteMenus(Func<IMenuWriteSession, Task<Result>> operation, CancellationToken cancellationToken = default) => Select("menus");
    }
}
