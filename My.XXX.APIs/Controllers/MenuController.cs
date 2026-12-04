using My.XXX.APIs.Common.Mapping;
using My.XXX.APIs.Common.Responses;
using My.XXX.APIs.Contracts.Menus;
using My.XXX.APIs.Contracts.Shared;
using My.XXX.Application.Menus;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace My.XXX.APIs.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public sealed class MenuController(MenuCommandService commands, MenuQueryService queries) : ControllerBase
{
    private static WireMapper Mapper => WireMapper.Instance;

    [HttpPost("add")]
    public async Task<ActionResult<APIResponse<bool>>> Add(CreateMenuRequest model)
    {
        var creation = Mapper.ToMenuCreation(model);
        var result = await commands.Add(creation, HttpContext.RequestAborted);
        return result.ToHttpResult(HttpContext.TraceIdentifier);
    }

    [HttpDelete("remove")]
    public async Task<ActionResult<APIResponse<bool>>> Remove(RemoveMenusRequest model)
    {
        return (await commands.Remove(model.MenuIds, HttpContext.RequestAborted)).ToHttpResult(HttpContext.TraceIdentifier);
    }

    [HttpPatch("edit")]
    public async Task<ActionResult<APIResponse<bool>>> Edit(UpdateMenuRequest model)
    {
        return (await commands.Update(Mapper.ToMenuModification(model), HttpContext.RequestAborted)).ToHttpResult(HttpContext.TraceIdentifier);
    }

    [HttpGet("Get/{menuId}")]
    public async Task<ActionResult<APIResponse<MenuResponse>>> Get(int menuId)
    {
        var result = await queries.FindAsync(menuId, HttpContext.RequestAborted);
        return result.ToMappedHttpResult(menu => Mapper.ToMenuResponse(menu)!, HttpContext.TraceIdentifier);
    }

    [HttpPost("List")]
    public async Task<ActionResult<APIResponse<PagedResponse<MenuResponse>>>> List(MenuQuery query)
    {
        var result = await queries.GetMenus(Mapper.ToListingQuery(query), HttpContext.RequestAborted);
        return result.ToMappedHttpResult(page => PagedResponse<MenuResponse>.Create(
            page.List.Select(m => Mapper.ToMenuResponse(m)!).ToList(), page.Total), HttpContext.TraceIdentifier);
    }

    [HttpPost("Search")]
    public async Task<ActionResult<APIResponse<PagedResponse<MenuSearchPickerResponse>>>> Search(MenuQuery query)
    {
        var result = await queries.SearchMenus(Mapper.ToListingQuery(query), HttpContext.RequestAborted);
        return result.ToMappedHttpResult(page => PagedResponse<MenuSearchPickerResponse>.Create(
            page.List.Select(m => Mapper.ToMenuSearchPicker(m)!).ToList(), page.Total), HttpContext.TraceIdentifier);
    }

    [HttpPost("Tree")]
    public async Task<ActionResult<APIResponse<List<MenuTreeResponse>>>> Tree()
    {
        return (await queries.GetTreeMenus(null, HttpContext.RequestAborted)).ToMappedHttpResult(menus => Mapper.ToMenuTreeResponses(menus), HttpContext.TraceIdentifier);
    }

    [HttpPost("DisplayTree")]
    public async Task<ActionResult<APIResponse<List<MenuTreeResponse>>>> DisplayTree()
    {
        return (await queries.GetTreeMenus(true, HttpContext.RequestAborted)).ToMappedHttpResult(menus => Mapper.ToMenuTreeResponses(menus), HttpContext.TraceIdentifier);
    }

    [HttpPatch("UpdateSort")]
    public async Task<ActionResult<APIResponse<bool>>> UpdateSort(ReorderMenuRequest model)
    {
        return (await commands.UpdateSort(Mapper.ToReorderCommand(model), HttpContext.RequestAborted)).ToHttpResult(HttpContext.TraceIdentifier);
    }
}
