using My.XXX.Application;
using My.XXX.Application.Abstractions.Results;
using My.XXX.Application.Authentication;
using My.XXX.Application.Authentication.Models;
using My.XXX.Application.Authentication.Ports;
using My.XXX.Application.Menus;
using My.XXX.Domain.Authentication.Models;
using My.XXX.Domain.Menus.Models;
using My.XXX.Domain.Menus.Policies;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace My.XXX.UnitTests;

[TestClass]
public sealed class CleanArchitectureTests
{
    [TestMethod]
    public void MenuTransitionPreservesSnapshotAndValidatesClearingAndHierarchy()
    {
        var rows = new List<MenuState> { new() { Id = 1, CreatedBy = "test", DisplayName = "root", Description = "keep", Icon = "old" }, new() { Id = 2, ParentId = 1, DisplayName = "child", CreatedBy = "test" } };
        var now = new DateTime(2026, 1, 1);
        var updated = MenuTransitions.Update(rows, new() { Id = 1, DisplayName = " new ", ClearFields = new() { MenuOptionalField.Icon } }, "alice", now);
        Assert.IsTrue(updated.IsSuccess);
        Assert.AreEqual("new", updated.Value.DisplayName);
        Assert.AreEqual("keep", updated.Value.Description);
        Assert.IsNull(updated.Value.Icon);
        Assert.AreEqual(now, updated.Value.UpdatedAt);
        Assert.AreEqual("old", rows[0].Icon);
        Assert.AreEqual("root", rows[0].DisplayName);
        Assert.IsTrue(MenuTransitions.Update(rows, new() { Id = 1, ParentId = 2 }, "alice", now).IsFailed);
        Assert.IsTrue(MenuTransitions.Update(rows, new() { Id = 1, ClearFields = new() { (MenuOptionalField)99 } }, "alice", now).IsFailed);
        Assert.AreEqual(0, rows[0].ParentId);
    }

    [TestMethod]
    public async Task SessionIssuanceReturnsBusinessFailureAndPersistsSuccessfulSession()
    {
        var store = new IdentityStore();
        var service = new SessionService(store, new Tokens(), TimeProvider.System, new SessionLifetime(60));
        var missing = await service.IssueAsync("missing");
        Assert.AreEqual("Authentication.UserUnavailable", ((BusinessFailure)missing.Errors.Single()).Code);
        Assert.IsNull(store.Saved);
        store.User = new UserIdentity { UserId = "alice" };
        var issued = await service.IssueAsync("alice");
        Assert.IsTrue(issued.IsSuccess);
        Assert.AreEqual("access", issued.Value.AccessToken);
        Assert.AreEqual("alice", store.Saved!.UserId);
    }

    [TestMethod]
    public void SessionLifetimeIsValidatedThroughRegisteredOptions()
    {
        var services = new ServiceCollection();
        services.AddApplicationServices();
        using var provider = services.BuildServiceProvider();
        Assert.ThrowsExactly<OptionsValidationException>(() => { _ = provider.GetRequiredService<IOptions<SessionOptions>>().Value; });
    }

    private sealed class Tokens : ITokenIssuer
    {
        public SessionTokens Create(UserIdentity user, string sessionId, string tokenId, DateTime expiry) => new("access", "refresh", 5);
    }
    private sealed class IdentityStore : IAuthenticationStore
    {
        public UserIdentity? User;
        public SessionState? Saved;
        public Task<UserIdentity?> GetUserAsync(string userId, CancellationToken cancellationToken = default) => Task.FromResult(User);
        public Task CreateSessionAsync(SessionState session, CancellationToken cancellationToken = default) { Saved = session; return Task.CompletedTask; }
        public Task SetUserAsync(UserIdentity user, bool enabled, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ActiveSession?> GetActiveSessionAsync(string id, DateTime now, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> RotateAsync(string id, string expected, string next, DateTime now, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task RevokeAsync(string id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
