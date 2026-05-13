using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentalManagement.Application.Dtos;
using RentalManagement.Application.Interfaces;
using RentalManagement.Domain.Entities;
using RentalManagement.Domain.Enums;
using RentalManagement.Infrastructure.Persistence;
using RentalManagement.WebApi.Common;

namespace RentalManagement.WebApi.Controllers;

[ApiController]
[Route("api/cash-registers")]
public class CashRegistersController : TenantControllerBase
{
    public CashRegistersController(AppDbContext db, ICurrentUser current) : base(db, current) { }

    [HttpGet]
    public async Task<IEnumerable<CashRegisterDto>> List()
    {
        var cid = await RequireCompanyAsync();
        return await Db.CashRegisters.Where(x => x.CompanyId == cid)
            .OrderBy(x => x.Name)
            .Select(x => new CashRegisterDto(x.Id, x.Name, x.Currency.ToString(), x.Note))
            .ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<CashRegisterDto>> Create([FromBody] CashRegisterUpsert dto)
    {
        var cid = await RequireCompanyAsync();
        Enum.TryParse<Currency>(dto.Currency, true, out var c);
        var e = new CashRegister
        {
            CompanyId = cid, Name = dto.Name, Currency = c, Note = dto.Note,
            CreatedBy = Current.UserId,
        };
        Db.CashRegisters.Add(e);
        await Db.SaveChangesAsync();
        await AuditAsync("create", "cash_register", e.Id);
        return new CashRegisterDto(e.Id, e.Name, e.Currency.ToString(), e.Note);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CashRegisterDto>> Update(Guid id, [FromBody] CashRegisterUpsert dto)
    {
        var cid = await RequireCompanyAsync();
        var e = await Db.CashRegisters.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (e == null) return NotFound();
        Enum.TryParse<Currency>(dto.Currency, true, out var c);
        e.Name = dto.Name; e.Currency = c; e.Note = dto.Note;
        await Db.SaveChangesAsync();
        await AuditAsync("update", "cash_register", e.Id);
        return new CashRegisterDto(e.Id, e.Name, e.Currency.ToString(), e.Note);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var cid = await RequireCompanyAsync();
        var e = await Db.CashRegisters.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (e == null) return NotFound();
        e.IsDeleted = true; e.DeletedAt = DateTime.UtcNow; e.DeletedBy = Current.UserId;
        await Db.SaveChangesAsync();
        await AuditAsync("delete", "cash_register", e.Id);
        return Ok(new { ok = true });
    }
}
