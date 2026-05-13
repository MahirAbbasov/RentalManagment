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
[Route("api/admin/categories")]
public class AdminCategoriesController : TenantControllerBase
{
    public AdminCategoriesController(AppDbContext db, ICurrentUser current) : base(db, current) { }

    [HttpGet]
    public async Task<IEnumerable<CategoryDto>> List()
        => await Db.InventoryCategories.OrderBy(c => c.MainGroup).ThenBy(c => c.SubGroup)
            .Select(c => new CategoryDto(c.Id, c.MainGroup, c.SubGroup))
            .ToListAsync();

    [HttpPost]
    public async Task<ActionResult<CategoryDto>> Create([FromBody] CategoryUpsert dto)
    {
        var c = new InventoryCategory
        {
            MainGroup = dto.MainGroup, SubGroup = dto.SubGroup, CreatedBy = Current.UserId,
        };
        Db.InventoryCategories.Add(c);
        await Db.SaveChangesAsync();
        await AuditAsync("create", "category", c.Id, dto);
        return new CategoryDto(c.Id, c.MainGroup, c.SubGroup);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CategoryDto>> Update(Guid id, [FromBody] CategoryUpsert dto)
    {
        var c = await Db.InventoryCategories.FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        c.MainGroup = dto.MainGroup; c.SubGroup = dto.SubGroup;
        await Db.SaveChangesAsync();
        await AuditAsync("update", "category", c.Id, dto);
        return new CategoryDto(c.Id, c.MainGroup, c.SubGroup);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var c = await Db.InventoryCategories.FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        c.IsDeleted = true; c.DeletedAt = DateTime.UtcNow; c.DeletedBy = Current.UserId;
        await Db.SaveChangesAsync();
        await AuditAsync("delete", "category", c.Id);
        return Ok(new { ok = true });
    }
}
