using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentalManagement.Application.Dtos;
using RentalManagement.Application.Interfaces;
using RentalManagement.Domain.Entities;
using RentalManagement.Infrastructure.Persistence;
using RentalManagement.WebApi.Common;

namespace RentalManagement.WebApi.Controllers;

[ApiController]
[Route("api/expense-types")]
public class ExpenseTypesController : TenantControllerBase
{
    public ExpenseTypesController(AppDbContext db, ICurrentUser current) : base(db, current) { }

    [HttpGet("main-categories")]
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public IEnumerable<string> MainCategories() => ReferenceData.ExpenseMainCategories;

    [HttpGet]
    public async Task<IEnumerable<ExpenseTypeDto>> List()
    {
        var cid = await RequireCompanyAsync();
        return await Db.ExpenseTypes.Where(x => x.CompanyId == cid)
            .OrderBy(x => x.MainCategory).ThenBy(x => x.Name)
            .Select(x => new ExpenseTypeDto(x.Id, x.Name, x.MainCategory, x.Note))
            .ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<ExpenseTypeDto>> Create([FromBody] ExpenseTypeUpsert dto)
    {
        var cid = await RequireCompanyAsync();
        var e = new ExpenseType
        {
            CompanyId = cid, Name = dto.Name, MainCategory = dto.MainCategory,
            Note = dto.Note, CreatedBy = Current.UserId,
        };
        Db.ExpenseTypes.Add(e);
        await Db.SaveChangesAsync();
        await AuditAsync("create", "expense_type", e.Id);
        return new ExpenseTypeDto(e.Id, e.Name, e.MainCategory, e.Note);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ExpenseTypeDto>> Update(Guid id, [FromBody] ExpenseTypeUpsert dto)
    {
        var cid = await RequireCompanyAsync();
        var e = await Db.ExpenseTypes.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (e == null) return NotFound();
        e.Name = dto.Name; e.MainCategory = dto.MainCategory; e.Note = dto.Note;
        await Db.SaveChangesAsync();
        await AuditAsync("update", "expense_type", e.Id);
        return new ExpenseTypeDto(e.Id, e.Name, e.MainCategory, e.Note);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var cid = await RequireCompanyAsync();
        var e = await Db.ExpenseTypes.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (e == null) return NotFound();
        e.IsDeleted = true; e.DeletedAt = DateTime.UtcNow; e.DeletedBy = Current.UserId;
        await Db.SaveChangesAsync();
        await AuditAsync("delete", "expense_type", e.Id);
        return Ok(new { ok = true });
    }
}
