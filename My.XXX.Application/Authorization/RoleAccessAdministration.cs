using My.XXX.Application.Abstractions.Results;
using My.XXX.Application.AccessControl.Ports;
using My.XXX.Domain.Authorization.Models;
using My.XXX.Domain.Authorization.Policies;
using FluentResults;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace My.XXX.Application.Authorization;

/// <summary>依次替换角色的菜单选择与权限码。</summary>
public sealed class RoleAccessAdministration(IRoleMenuTransaction roleMenus, IPermissionTransaction rolePermissions, UseCaseAuthorization authorization, TimeProvider clock)
{
    private readonly RoleMenuMutations menus = new(clock);
    private readonly PermissionMutations permissions = new();

    public async Task<Result> ReplaceAsync(Guid roleId, List<int> menuIds, List<string> codes,
        CancellationToken cancellationToken = default)
    {
        var access = await authorization.RequireAnyAsync(cancellationToken, PermissionCodes.PermissionsWrite);
        if (access.IsFailed) return Result.Fail(access.Errors);
        var menuAccess = await authorization.RequireAnyAsync(cancellationToken, PermissionCodes.MenuRoleMenus);
        if (menuAccess.IsFailed) return Result.Fail(menuAccess.Errors);
        var validation = RoleMenuChanges.Validate(roleId, menuIds, RoleMenuChange.Replace).ToResult();
        if (validation.IsSuccess) validation = PermissionSelection.Validate(roleId, codes).ToResult();
        if (validation.IsFailed) return validation;
        var menuResult = await roleMenus.ExecuteRoleMenus(
            session => menus.SetRoleMenus(session, roleId, menuIds, RoleMenuChange.Replace, access.Value.UserId, cancellationToken),
            cancellationToken);
        if (menuResult.IsFailed)
        {
            return menuResult;
        }

        var result = await rolePermissions.ExecutePermissions(
            session => permissions.ReplaceAsync(session, roleId, codes, cancellationToken),
            cancellationToken);
        if (result.IsSuccess)
        {
            authorization.InvalidatePermissions();
        }
        return result;
    }
}
