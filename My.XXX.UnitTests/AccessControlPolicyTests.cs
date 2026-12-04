using My.XXX.Domain.Abstractions;
using My.XXX.Domain.Menus.Models;
using My.XXX.Domain.Menus.Policies;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;

namespace My.XXX.UnitTests;

[TestClass]
public sealed class AccessControlPolicyTests
{
    [TestMethod]
    public void ParentCanOnlyBeDeletedWithItsChildren()
    {
        var menus = new List<MenuState> { new() { Id = 1, DisplayName = "root", CreatedBy = "test" }, new() { Id = 2, ParentId = 1, DisplayName = "child", CreatedBy = "test" } };
        var failure = MenuRemoval.Validate(menus, new[] { 1 });
        Assert.AreEqual("Menu.HasChildren", ((BusinessError)failure.Errors.Single()).Code);
        Assert.IsTrue(MenuRemoval.Validate(menus, new[] { 1, 2, 2 }).IsSuccess);
        Assert.IsTrue(MenuRemoval.Validate(menus, new[] { 3 }).IsFailed);
        Assert.IsTrue(MenuRemoval.Validate(menus, Array.Empty<int>()).IsFailed);
    }

}
