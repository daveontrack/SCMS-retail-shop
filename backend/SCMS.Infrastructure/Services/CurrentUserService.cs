using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using SCMS.Application.Interfaces;
using SCMS.Core.Entities;

namespace SCMS.Infrastructure.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid UserId
    {
        get
        {
            var context = _httpContextAccessor.HttpContext;
            if (context == null || context.User == null || !context.User.Identity?.IsAuthenticated == true)
                return Guid.Empty;

            // Try ClaimsTypes.NameIdentifier first, then "sub" claim
            var userIdValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                              ?? context.User.FindFirstValue("sub");

            if (Guid.TryParse(userIdValue, out var userId))
                return userId;

            return Guid.Empty;
        }
    }

    public string Role
    {
        get
        {
            var context = _httpContextAccessor.HttpContext;
            if (context == null || context.User == null)
                return string.Empty;

            // Try RoleClaim first ( configured as ClaimTypes.Role ), then explicit role claim
            var roleValue = context.User.FindFirstValue(ClaimTypes.Role)
                            ?? context.User.FindFirstValue("role");

            return roleValue ?? string.Empty;
        }
    }

    public bool IsAuthenticated
    {
        get
        {
            var context = _httpContextAccessor.HttpContext;
            return context != null && context.User != null && context.User.Identity?.IsAuthenticated == true;
        }
    }
}