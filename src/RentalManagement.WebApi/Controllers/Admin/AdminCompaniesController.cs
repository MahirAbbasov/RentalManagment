using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentalManagement.Application.Dtos;
using RentalManagement.Application.Interfaces;
using RentalManagement.Domain.Entities;
using RentalManagement.Infrastructure.Persistence;
using RentalManagement.WebApi.Common;

namespace RentalManagement.WebApi.Controllers.Admin;

[Authorize(Policy = "AdminOnly")]
[ApiController]
[Route("api/admin/companies")]
public class AdminCompaniesController : TenantControllerBase
{
    public AdminCompaniesController(AppDbContext db, ICurrentUser current) : base(db, current) { }

    [HttpGet]
    public async Task<IEnumerable<CompanyDto>> List()
        => await Db.Companies.OrderBy(c => c.Name)
            .Select(c => new CompanyDto(c.Id, c.Name, c.Tin, c.Address, c.Phone, c.Email, c.CreatedAt))
            .ToListAsync();

    [HttpPost]
    public async Task<ActionResult<CompanyDto>> Create([FromBody] CompanyUpsert dto)
    {
        var c = new Company
        {
            Name = dto.Name, Tin = dto.Tin, Address = dto.Address,
            Phone = dto.Phone, Email = dto.Email,
            CreatedBy = Current.UserId,
        };
        Db.Companies.Add(c);
        await Db.SaveChangesAsync();
        await AuditAsync("create", "company", c.Id, dto);
        return new CompanyDto(c.Id, c.Name, c.Tin, c.Address, c.Phone, c.Email, c.CreatedAt);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CompanyDto>> Update(Guid id, [FromBody] CompanyUpsert dto)
    {
        var c = await Db.Companies.FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        c.Name = dto.Name; c.Tin = dto.Tin; c.Address = dto.Address;
        c.Phone = dto.Phone; c.Email = dto.Email;
        await Db.SaveChangesAsync();
        await AuditAsync("update", "company", c.Id, dto);
        return new CompanyDto(c.Id, c.Name, c.Tin, c.Address, c.Phone, c.Email, c.CreatedAt);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var c = await Db.Companies.FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        c.IsDeleted = true;
        c.DeletedAt = DateTime.UtcNow;
        c.DeletedBy = Current.UserId;
        await Db.SaveChangesAsync();
        await AuditAsync("delete", "company", c.Id);
        return Ok(new { ok = true });
    }
}
