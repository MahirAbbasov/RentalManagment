using Microsoft.AspNetCore.Http;
using RentalManagement.Application.Interfaces;
using System.Security.Claims;

namespace RentalManagement.WebApi.Auth;

/// <summary>
/// Resolves the current authenticated user + tenant (CompanyId) from
/// HttpContext claims and the <c>x-company-id</c> header / query param.
/// </summary>
public class CurrentUserService : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;
    public CurrentUserService(IHttpContextAccessor accessor) => _accessor = accessor;

    private HttpContext? Ctx => _accessor.HttpContext;

    public Guid? UserId
    {
        get
        {
            var v = Ctx?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? Ctx?.User?.FindFirst("sub")?.Value;
            return Guid.TryParse(v, out var id) ? id : null;
        }
    }

    public string? Username => Ctx?.User?.FindFirst("username")?.Value
                               ?? Ctx?.User?.Identity?.Name;

    public string? Role => Ctx?.User?.FindFirst("role")?.Value
                           ?? Ctx?.User?.FindFirst(ClaimTypes.Role)?.Value;

    public Guid? CompanyId
    {
        get
        {
            var raw = Ctx?.Request.Headers["x-company-id"].FirstOrDefault()
                   ?? Ctx?.Request.Query["company_id"].FirstOrDefault();
            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }

    public string Ip
    {
        get
        {
            var fwd = Ctx?.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(fwd))
                return fwd.Split(',')[0].Trim();
            return Ctx?.Connection?.RemoteIpAddress?.ToString() ?? "";
        }
    }
}
