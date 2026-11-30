using My.XXX.APIs.Contracts.Menus;
using System;
using System.Collections.Generic;

namespace My.XXX.APIs.Contracts.Authentication;

public class UserInfoResponse
{
    public required string UserId { get; set; }
    public required string UserName { get; set; }
    public List<string> Roles { get; set; } = [];
    public List<Guid> RoleIds { get; set; } = [];
    public List<MenuTreeResponse> Menus { get; set; } = [];
    public required string Email { get; set; }
}
