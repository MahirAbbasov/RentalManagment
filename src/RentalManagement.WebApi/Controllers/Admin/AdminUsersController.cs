using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentalManagement.Application.Dtos;
using RentalManagement.Application.Interfaces;
using RentalManagement.Domain.Entities;
using RentalManagement.Domain.Enums;
using RentalManagement.Infrastructure.Persistence;
using RentalManagement.WebApi.Common;

namespace RentalManagement.WebApi.Controllers.Admin;

[Authorize(Policy = "AdminOnly")]
[ApiController]
[Route("api/admin/users")]
public class AdminUsersController : TenantControllerBase
{
    private readonly IPasswordHasher _hasher;

    public AdminUsersController(AppDbContext db, ICurrentUser current, IPasswordHasher hasher)
        : base(db, current) { _hasher = hasher; }

    private async Task<UserDto> ToDto(User u)
    {
        var cids = await Db.UserCompanyAccesses.Where(x => x.UserId == u.Id)
            .Select(x => x.CompanyId).ToListAsync();
        return new UserDto(u.Id, u.Username, u.FullName, u.Role.ToString().ToLowerInvariant(),
            cids, u.IsActive, u.CreatedAt, u.LastLoginAt);
    }

    [HttpGet]
    public async Task<IEnumerable<UserDto>> List()
    {
        var users = await Db.Users.OrderBy(u => u.Username).ToListAsync();
        var result = new List<UserDto>();
        foreach (var u in users) result.Add(await ToDto(u));
        return result;
    }

    [HttpPost]
    public async Task<ActionResult<UserDto>> Create([FromBody] UserCreate dto)
    {
        var username = dto.Username.Trim().ToLowerInvariant();
        if (await Db.Users.IgnoreQueryFilters().AnyAsync(x => x.Username == username))
            return BadRequest(new { detail = "Username already exists" });

        if (!Enum.TryParse<UserRole>(dto.Role, true, out var role)) role = UserRole.User;

        var u = new User
        {
            Username = username,
            PasswordHash = _hasher.Hash(dto.Password),
            FullName = dto.FullName,
            Role = role,
            IsActive = dto.IsActive,
            CreatedBy = Current.UserId,
        };
        Db.Users.Add(u);
        await Db.SaveChangesAsync();

        foreach (var cid in dto.CompanyIds.Distinct())
            Db.UserCompanyAccesses.Add(new UserCompanyAccess { UserId = u.Id, CompanyId = cid });
        await Db.SaveChangesAsync();

        await AuditAsync("create", "user", u.Id, new { username });
        return await ToDto(u);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UserDto>> Update(Guid id, [FromBody] UserUpdate dto)
    {
        var u = await Db.Users.FirstOrDefaultAsync(x => x.Id == id);
        if (u == null) return NotFound();

        if (!string.IsNullOrWhiteSpace(dto.Password))
            u.PasswordHash = _hasher.Hash(dto.Password);
        if (dto.FullName != null) u.FullName = dto.FullName;
        if (dto.IsActive.HasValue) u.IsActive = dto.IsActive.Value;
        if (!string.IsNullOrWhiteSpace(dto.Role)
            && Enum.TryParse<UserRole>(dto.Role, true, out var r)) u.Role = r;

        if (dto.CompanyIds != null)
        {
            var existing = Db.UserCompanyAccesses.Where(x => x.UserId == u.Id);
            Db.UserCompanyAccesses.RemoveRange(existing);
            foreach (var cid in dto.CompanyIds.Distinct())
                Db.UserCompanyAccesses.Add(new UserCompanyAccess { UserId = u.Id, CompanyId = cid });
        }

        await Db.SaveChangesAsync();
        await AuditAsync("update", "user", u.Id);
        return await ToDto(u);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var u = await Db.Users.FirstOrDefaultAsync(x => x.Id == id);
        if (u == null) return NotFound();
        u.IsDeleted = true;
        u.DeletedAt = DateTime.UtcNow;
        u.DeletedBy = Current.UserId;
        await Db.SaveChangesAsync();
        await AuditAsync("delete", "user", u.Id);
        return Ok(new { ok = true });
    }
}
