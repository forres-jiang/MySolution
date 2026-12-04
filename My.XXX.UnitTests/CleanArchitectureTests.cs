using Microsoft.VisualStudio.TestTools.UnitTesting;
using My.XXX.Domain.Menus.Models;
using My.XXX.Domain.Menus.Policies;
using System;
using System.Collections.Generic;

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

}
