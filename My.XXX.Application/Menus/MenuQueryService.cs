using My.XXX.Application.Abstractions;
using My.XXX.Application.Abstractions.Results;
using My.XXX.Application.Menus.Mapping;
using My.XXX.Application.Menus.Models;
using My.XXX.Application.Menus.Ports;
using My.XXX.Application.Menus.Queries;
using My.XXX.Domain.Menus.Policies;
using FluentResults;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
namespace My.XXX.Application.Menus;

public sealed class MenuQueryService(IMenuReadRepository _menuRepository, ApplicationMapper _mapper)
{
    public async Task<Result<MenuView>> FindAsync(int menuId, CancellationToken cancellationToken = default)
    {
        var menu = (await _menuRepository.Get(menuId, cancellationToken));
        if (menu == null) return Result.Fail<MenuView>(MenuErrors.NotFound().ToError());
        return Result.Ok(_mapper.ToMenuView(menu));
    }

    public async Task<Result<List<MenuView>>> GetTreeMenus(bool? isDisplay, CancellationToken cancellationToken = default)
    {
        var menus = await _menuRepository.GetMenus(isDisplay: isDisplay, cancellationToken: cancellationToken);
        return Result.Ok(_mapper.ToTreeViews(MenuTree.Build(menus.Select(menu => new MenuNode(menu)).ToList())));
    }

    public async Task<Result<Paged<MenuView>>> SearchMenus(MenuListingQuery query, CancellationToken cancellationToken = default) =>
        await Search(query, picker: true, cancellationToken);

    public async Task<Result<Paged<MenuView>>> GetMenus(MenuListingQuery query, CancellationToken cancellationToken = default) =>
        await Search(query, picker: false, cancellationToken);

    private async Task<Result<Paged<MenuView>>> Search(MenuListingQuery query, bool picker, CancellationToken cancellationToken = default)
    {
        var paging = My.XXX.Application.Abstractions.Models.PageWindow.FromRequest(query.PageIndex, query.PageSize);
        var criteria = new MenuSearch(query.DisplayName, picker ? false : query.IsAction,
            picker || query.IsDisplay, query.ParentId, paging.PageIndex, paging.Size,
            picker ? MenuSort.ParentThenNumber : MenuSort.RecentFirst);
        var page = (await _menuRepository.Search(criteria, cancellationToken));
        var result = page.List.Select(menu => _mapper.ToMenuView(menu)).ToList();
        return Result.Ok(Paged<MenuView>.Create(result, page.Total));
    }
}
