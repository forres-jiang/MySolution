using My.XXX.APIs.Contracts.Menus;
using System;
using System.Collections.Generic;

namespace My.XXX.APIs.Contracts.Authentication;

public class UserInfoResponse
{
    public required string UserId { get; set; }
    public required string UserName { get; set; }
    public required string Email { get; set; }
}
