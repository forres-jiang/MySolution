using FluentResults;
using My.XXX.Domain.Menus.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace My.XXX.Application.AccessControl.Ports;

/// <summary>为菜单用例提供写入会话。</summary>
public interface IMenuWriteSessionProvider
{
    Task<Result> ExecuteMenus(Func<IMenuWriteSession, Task<Result>> operation, CancellationToken cancellationToken = default);
}

public interface IMenuWriteSession
{
    Task<List<MenuState>> LoadMenus(CancellationToken cancellationToken = default);
    Task<List<MenuStructure>> LoadMenuStructure(CancellationToken cancellationToken = default);
    Task<MenuState?> LoadMenu(int id, CancellationToken cancellationToken = default);
    Task<int> Insert(MenuState menu, CancellationToken cancellationToken = default);
    Task<int> Update(MenuState menu, CancellationToken cancellationToken = default);
    Task<int> Remove(List<int> ids, string userId, DateTime timestamp, CancellationToken cancellationToken = default);
}