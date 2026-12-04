using My.XXX.Application.Abstractions.Ports;
using My.XXX.Application.Abstractions.Results;
using My.XXX.Application.Authentication;
using My.XXX.Application.AccessControl.Ports;
using My.XXX.Application.Menus.Models;
using My.XXX.Domain.Menus.Models;
using FluentResults;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace My.XXX.Application.Menus;

/// <summary>校验菜单命令并执行写入。</summary>
public sealed class MenuCommandService(IMenuTransaction transaction, ICurrentUser currentUser)
{
    private readonly MenuMutations mutations = new();

    public async Task<Result> Add(MenuCreation menu, CancellationToken cancellationToken = default)
    {
        var validation = MenuMutations.ValidateAdd(menu);

        Task<Result> AddMenu(IMenuWriteSession session, string userId)
        {
            return mutations.Add(session, menu, userId, cancellationToken);
        }

        var result = await Execute(validation, AddMenu, cancellationToken);
        return result;
    }

    public async Task<Result> Update(MenuModification menu, CancellationToken cancellationToken = default)
    {
        var validation = MenuMutations.ValidateUpdate(menu);

        return await Execute(
            validation,
            (session, userId) => mutations.Update(session, menu, userId, cancellationToken),
            cancellationToken);
    }

    public async Task<Result> Remove(List<int> ids, CancellationToken cancellationToken = default)
    {
        var validation = MenuMutations.ValidateRemove(ids);

        return await Execute(
            validation,
            (session, userId) => mutations.Remove(session, ids, userId, cancellationToken),
            cancellationToken);
    }

    public async Task<Result> UpdateSort(MenuReorderCommand command, CancellationToken cancellationToken = default)
    {
        return await Execute(
            Result.Ok(),
            (session, userId) => mutations.Move(session, command, userId, cancellationToken),
            cancellationToken);
    }

    private async Task<Result> Execute(
        Result validation,
        Func<IMenuWriteSession, string, Task<Result>> operation,
        CancellationToken cancellationToken)
    {
        if (validation.IsFailed)
        {
            return validation;
        }

        var user = currentUser.User;
        if (user == null)
        {
            return Result.Fail(AuthenticationErrors.UserUnavailable().ToError());
        }

        return await transaction.ExecuteMenus(session => operation(session, user.UserId), cancellationToken);
    }
}
