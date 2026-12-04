using FluentResults;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using My.XXX.Application.AccessControl.Ports;
using My.XXX.Application.Menus;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace My.XXX.UnitTests;

[TestClass]
public sealed class ApplicationBoundaryTests
{
    [TestMethod]
    public async Task InvalidRequestsDoNotOpenWriteSessions()
    {
        var sessionProvider = new WriteSessionProvider();
        var menu = new MenuCommandService(sessionProvider);
        Assert.IsTrue((await menu.Add(null!)).IsFailed);
        Assert.IsTrue((await menu.Update(new() { Id = 1, ClearFields = new() { "Id" } })).IsFailed);
        Assert.IsNull(sessionProvider.Scope);
    }

    [TestMethod]
    public async Task UseCasesSelectOnlyTheirRequiredWriteCapabilities()
    {
        var sessionProvider = new WriteSessionProvider();
        var menu = new MenuCommandService(sessionProvider);
        await menu.Remove(new() { 1 });
        Assert.AreEqual("menus", sessionProvider.Scope);
    }


    private sealed class WriteSessionProvider : IMenuWriteSessionProvider
    {
        public string? Scope;
        private Task<Result> Select(string scope) { Scope = scope; return Task.FromResult(Result.Ok()); }
        public Task<Result> ExecuteMenus(Func<IMenuWriteSession, Task<Result>> operation, CancellationToken cancellationToken = default) => Select("menus");
    }
}
