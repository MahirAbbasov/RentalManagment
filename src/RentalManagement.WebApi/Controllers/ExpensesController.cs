using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentalManagement.Application.Dtos;
using RentalManagement.Application.Interfaces;
using RentalManagement.Domain.Entities;
using RentalManagement.Infrastructure.Persistence;
using RentalManagement.WebApi.Common;

namespace RentalManagement.WebApi.Controllers;

[ApiController]
[Route("api/expenses")]
public class ExpensesController : TenantControllerBase
{
    public ExpensesController(AppDbContext db, ICurrentUser current) : base(db, current) { }

    private static ExpenseDto Map(Expense e) => new(e.Id, e.ExpenseDate, e.InventoryId,
        e.ExpenseTypeId, e.Amount, e.CashRegisterId, e.Note, e.CreatedAt);

    [HttpGet]
    public async Task<IEnumerable<ExpenseDto>> List()
    {
        var cid = await RequireCompanyAsync();
        return (await Db.Expenses.Where(x => x.CompanyId == cid)
            .OrderByDescending(x => x.ExpenseDate).ToListAsync()).Select(Map);
    }

    [HttpPost]
    public async Task<ActionResult<ExpenseDto>> Create([FromBody] ExpenseUpsert dto)
    {
        var cid = await RequireCompanyAsync();
        var e = new Expense
        {
            CompanyId = cid, ExpenseDate = dto.ExpenseDate, InventoryId = dto.InventoryId,
            ExpenseTypeId = dto.ExpenseTypeId, Amount = dto.Amount,
            CashRegisterId = dto.CashRegisterId, Note = dto.Note, CreatedBy = Current.UserId,
        };
        Db.Expenses.Add(e);
        await Db.SaveChangesAsync();
        await AuditAsync("create", "expense", e.Id);
        return Map(e);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ExpenseDto>> Update(Guid id, [FromBody] ExpenseUpsert dto)
    {
        var cid = await RequireCompanyAsync();
        var e = await Db.Expenses.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (e == null) return NotFound();
        e.ExpenseDate = dto.ExpenseDate; e.InventoryId = dto.InventoryId;
        e.ExpenseTypeId = dto.ExpenseTypeId; e.Amount = dto.Amount;
        e.CashRegisterId = dto.CashRegisterId; e.Note = dto.Note;
        await Db.SaveChangesAsync();
        await AuditAsync("update", "expense", e.Id);
        return Map(e);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var cid = await RequireCompanyAsync();
        var e = await Db.Expenses.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (e == null) return NotFound();
        e.IsDeleted = true; e.DeletedAt = DateTime.UtcNow; e.DeletedBy = Current.UserId;
        await Db.SaveChangesAsync();
        await AuditAsync("delete", "expense", e.Id);
        return Ok(new { ok = true });
    }
}
