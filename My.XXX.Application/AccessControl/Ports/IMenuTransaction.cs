using My.XXX.Domain.Menus.Models;
using FluentResults;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace My.XXX.Application.AccessControl.Ports;

/// <summary>为菜单用例提供写入会话。</summary>
public interface IMenuTransaction
{
    Task<Result> ExecuteMenus(Func<IMenuWriteSession, Task<Result>> operation, CancellationToken cancellationToken = default);
}

/// <summary>为角色菜单分配提供写入会话。</summary>
public interface IRoleMenuTransaction
{
    Task<Result> ExecuteRoleMenus(Func<IRoleMenuWriteSession, Task<Result>> operation, CancellationToken cancellationToken = default);
}

/// <summary>为角色权限操作提供写入会话，权限写入前递增修订号。</summary>
public interface IPermissionTransaction
{
    Task<Result> ExecutePermissions(Func<IPermissionWriteSession, Task<Result>> operation, CancellationToken cancellationToken = default);
}

/// <summary>提供持久化操作，仅在执行回调期间可用。</summary>
public interface IAccessControlWriteSession : IMenuWriteSession, IRoleMenuWriteSession, IPermissionWriteSession { }

public interface IMenuWriteSession
{
    Task<List<MenuState>> LoadMenus(CancellationToken cancellationToken = default);
    Task<List<MenuStructure>> LoadMenuStructure(CancellationToken cancellationToken = default);
    Task<MenuState?> LoadMenu(int id, CancellationToken cancellationToken = default);
    Task<int> Insert(MenuState menu, CancellationToken cancellationToken = default);
    Task<int> Update(MenuState menu, CancellationToken cancellationToken = default);
    Task<int> Remove(List<int> ids, string userId, DateTime timestamp, CancellationToken cancellationToken = default);
}

public interface IRoleMenuWriteSession
{
    Task<List<int>> LoadMenuIds(CancellationToken cancellationToken = default);
    Task<List<int>> LoadRoleMenus(Guid roleId, CancellationToken cancellationToken = default);
    Task<bool> ApplyRoleChanges(Guid roleId, List<int> additions, List<int> removals, string userId, DateTime timestamp, CancellationToken cancellationToken = default);
}

public interface IPermissionWriteSession
{
    Task ReplaceRolePermissions(Guid roleId, List<string> codes, CancellationToken cancellationToken = default);
}
