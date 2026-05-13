using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentalManagement.Application.Dtos;
using RentalManagement.Application.Interfaces;
using RentalManagement.Domain.Entities;
using RentalManagement.Infrastructure.Persistence;

namespace RentalManagement.WebApi.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenService _jwt;
    private readonly ICurrentUser _current;

    public AuthController(AppDbContext db, IPasswordHasher hasher, IJwtTokenService jwt, ICurrentUser current)
    { _db = db; _hasher = hasher; _jwt = jwt; _current = current; }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest req)
    {
        var username = req.Username.Trim().ToLowerInvariant();
        var user = await _db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Username == username);

        var ok = user != null && user.IsActive && !user.IsDeleted
                 && _hasher.Verify(req.Password, user.PasswordHash);

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = user?.Id,
            Username = username,
            Action = ok ? "login" : "login_failed",
            Entity = "auth",
            EntityId = user?.Id,
            Ip = _current.Ip,
        });

        if (!ok)
        {
            await _db.SaveChangesAsync();
            return Unauthorized(new { detail = "Invalid credentials" });
        }

        user!.LastLoginAt = DateTime.UtcNow;
        user.LastLoginIp = _current.Ip;
        await _db.SaveChangesAsync();

        var companyIds = await _db.UserCompanyAccesses
            .Where(x => x.UserId == user.Id)
            .Select(x => x.CompanyId)
            .ToListAsync();

        var role = user.Role.ToString().ToLowerInvariant();
        var token = _jwt.Create(user.Id, user.Username, role);

        // Cookie (HTTP-only) — frontend may rely on it
        Response.Cookies.Append("access_token", token, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddHours(12),
            Path = "/",
        });

        return new LoginResponse(user.Id, user.Username, user.FullName, role, companyIds, user.IsActive, token);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await _db.AuditLogs.AddAsync(new AuditLog
        {
            UserId = _current.UserId,
            Username = _current.Username,
            Action = "logout",
            Entity = "auth",
            EntityId = _current.UserId,
            Ip = _current.Ip,
        });
        await _db.SaveChangesAsync();
        Response.Cookies.Delete("access_token");
        return Ok(new { ok = true });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<CurrentUserDto>> Me()
    {
        if (_current.UserId == null) return Unauthorized();
        var u = await _db.Users.FirstOrDefaultAsync(x => x.Id == _current.UserId);
        if (u == null) return Unauthorized();
        var companyIds = await _db.UserCompanyAccesses
            .Where(x => x.UserId == u.Id)
            .Select(x => x.CompanyId).ToListAsync();
        return new CurrentUserDto(u.Id, u.Username, u.FullName,
            u.Role.ToString().ToLowerInvariant(), companyIds, u.IsActive);
    }
}
