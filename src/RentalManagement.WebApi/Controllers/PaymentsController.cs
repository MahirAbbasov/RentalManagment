using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentalManagement.Application.Dtos;
using RentalManagement.Application.Interfaces;
using RentalManagement.Domain.Entities;
using RentalManagement.Infrastructure.Persistence;
using RentalManagement.WebApi.Common;

namespace RentalManagement.WebApi.Controllers;

[ApiController]
[Route("api/payments")]
public class PaymentsController : TenantControllerBase
{
    public PaymentsController(AppDbContext db, ICurrentUser current) : base(db, current) { }

    private async Task<string> NextPaymentNumberAsync(Guid cid)
    {
        var year = DateTime.UtcNow.Year;
        var count = await Db.Payments.IgnoreQueryFilters().CountAsync(c => c.CompanyId == cid);
        return $"P-{year}-{count + 1:D5}";
    }

    private static PaymentDto Map(Payment p) => new(p.Id, p.PaymentNumber, p.PaymentDate,
        p.ContractId, p.Amount, p.CashRegisterId, p.Note, p.CreatedAt);

    [HttpGet]
    public async Task<IEnumerable<PaymentDto>> List()
    {
        var cid = await RequireCompanyAsync();
        return (await Db.Payments.Where(x => x.CompanyId == cid)
            .OrderByDescending(x => x.PaymentDate).ToListAsync()).Select(Map);
    }

    [HttpPost]
    public async Task<ActionResult<PaymentDto>> Create([FromBody] PaymentUpsert dto)
    {
        var cid = await RequireCompanyAsync();
        var p = new Payment
        {
            CompanyId = cid, PaymentNumber = await NextPaymentNumberAsync(cid),
            PaymentDate = dto.PaymentDate, ContractId = dto.ContractId, Amount = dto.Amount,
            CashRegisterId = dto.CashRegisterId, Note = dto.Note, CreatedBy = Current.UserId,
        };
        Db.Payments.Add(p);
        await Db.SaveChangesAsync();
        await AuditAsync("create", "payment", p.Id);
        return Map(p);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<PaymentDto>> Update(Guid id, [FromBody] PaymentUpsert dto)
    {
        var cid = await RequireCompanyAsync();
        var p = await Db.Payments.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (p == null) return NotFound();
        p.PaymentDate = dto.PaymentDate; p.ContractId = dto.ContractId; p.Amount = dto.Amount;
        p.CashRegisterId = dto.CashRegisterId; p.Note = dto.Note;
        await Db.SaveChangesAsync();
        await AuditAsync("update", "payment", p.Id);
        return Map(p);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var cid = await RequireCompanyAsync();
        var p = await Db.Payments.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (p == null) return NotFound();
        p.IsDeleted = true; p.DeletedAt = DateTime.UtcNow; p.DeletedBy = Current.UserId;
        await Db.SaveChangesAsync();
        await AuditAsync("delete", "payment", p.Id);
        return Ok(new { ok = true });
    }
}
