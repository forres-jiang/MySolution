using My.XXX.Application.Authentication.Ports;
using My.XXX.Domain.Authentication.Models;
using Microsoft.AspNetCore.Http;
using System;
using System.Security.Claims;

namespace My.XXX.APIs.Common.Authentication;

public sealed class HttpCurrentRequest : IAuthenticationSession
{
    private readonly IHttpContextAccessor _accessor;

    public HttpCurrentRequest(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public bool IsAuthenticated => Principal.Identity?.IsAuthenticated == true;
    public string? SessionId => Principal.FindFirstValue("sid");
    public string? TokenId => Principal.FindFirstValue("jti");

    private ClaimsPrincipal Principal => _accessor.HttpContext?.User ?? new ClaimsPrincipal();

    public UserIdentity? User
    {
        get
        {
            var principal = Principal;
            if (principal.Identity?.IsAuthenticated != true) return null;
            return new UserIdentity
            {
                UserId = principal.FindFirstValue(ClaimTypes.NameIdentifier)!,
                UserName = principal.FindFirstValue(ClaimTypes.Name)!,
                Email = principal.FindFirstValue(ClaimTypes.Email)!,
            };
        }
    }

    public DateTime TokenExpirationTime =>
        long.TryParse(Principal.FindFirstValue("exp"), out var seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds).LocalDateTime
            : DateTime.MinValue;
}
