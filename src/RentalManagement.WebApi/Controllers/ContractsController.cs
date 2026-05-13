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
[Route("api/contracts")]
public class ContractsController : TenantControllerBase
{
    public ContractsController(AppDbContext db, ICurrentUser current) : base(db, current) { }

    private async Task<string> NextContractNumberAsync(Guid cid)
    {
        var year = DateTime.UtcNow.Year;
        var count = await Db.Contracts.IgnoreQueryFilters().CountAsync(c => c.CompanyId == cid);
        return $"M-{year}-{count + 1:D5}";
    }

    private static ContractDto Map(Contract c) => new(
        c.Id, c.ContractNumber, c.ContractDate, c.CustomerType.ToString().ToLowerInvariant(),
        c.CustomerId,
        c.Items.Select(i => new ContractItemDto(i.InventoryId, i.Price)).ToList(),
        c.StartDate, c.EndDate, c.RentalType.ToString().ToLowerInvariant(),
        c.TotalAmount, c.Prepayment, c.Deposit,
        c.RecurringDate.ToString().ToLowerInvariant(), c.Note,
        c.Status.ToString().ToLowerInvariant(), c.CreatedAt, c.IsDeleted);

    [HttpGet]
    public async Task<IEnumerable<ContractDto>> List([FromQuery] bool include_deleted = false)
    {
        var cid = await RequireCompanyAsync();
        var q = Db.Contracts.IgnoreQueryFilters().Include(c => c.Items)
            .Where(x => x.CompanyId == cid);
        if (!include_deleted) q = q.Where(x => !x.IsDeleted);
        var list = await q.OrderByDescending(c => c.ContractDate).ToListAsync();
        return list.Select(Map);
    }

    [HttpGet("{id:guid}/summary")]
    public async Task<ActionResult<ContractSummaryDto>> Summary(Guid id)
    {
        var cid = await RequireCompanyAsync();
        var c = await Db.Contracts.Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (c == null) return NotFound();

        var paid = await Db.Payments.Where(p => p.ContractId == id).SumAsync(p => (decimal?)p.Amount) ?? 0m;
        var debt = c.TotalAmount - c.Prepayment - paid;
        var days = (c.EndDate.DayNumber - c.StartDate.DayNumber);
        return new ContractSummaryDto(c.TotalAmount, c.Prepayment, paid, debt,
            days, c.Items.Count, c.Status.ToString().ToLowerInvariant());
    }

    [HttpGet("{id:guid}/inventory")]
    public async Task<IEnumerable<object>> Inventory(Guid id)
    {
        var cid = await RequireCompanyAsync();
        var c = await Db.Contracts.Include(x => x.Items).ThenInclude(i => i.Inventory)
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (c == null) return Enumerable.Empty<object>();
        return c.Items.Select(i => new
        {
            inventory_id = i.InventoryId, price = i.Price,
            code = i.Inventory?.Code, name = i.Inventory?.Name,
        });
    }

    [HttpGet("{id:guid}/payments")]
    public async Task<IEnumerable<PaymentDto>> Payments(Guid id)
    {
        var cid = await RequireCompanyAsync();
        return await Db.Payments.Where(p => p.CompanyId == cid && p.ContractId == id)
            .OrderByDescending(p => p.PaymentDate)
            .Select(p => new PaymentDto(p.Id, p.PaymentNumber, p.PaymentDate, p.ContractId,
                p.Amount, p.CashRegisterId, p.Note, p.CreatedAt))
            .ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<ContractDto>> Create([FromBody] ContractUpsert dto)
    {
        var cid = await RequireCompanyAsync();
        Enum.TryParse<CustomerType>(dto.CustomerType, true, out var ct);
        Enum.TryParse<RentalType>(dto.RentalType, true, out var rt);
        Enum.TryParse<RecurringDate>(dto.RecurringDate, true, out var rd);
        Enum.TryParse<ContractStatus>(dto.Status, true, out var st);

        var c = new Contract
        {
            CompanyId = cid,
            ContractNumber = await NextContractNumberAsync(cid),
            ContractDate = dto.ContractDate,
            CustomerType = ct, CustomerId = dto.CustomerId,
            StartDate = dto.StartDate, EndDate = dto.EndDate,
            RentalType = rt, Prepayment = dto.Prepayment, Deposit = dto.Deposit,
            RecurringDate = rd, Note = dto.Note, Status = st,
            TotalAmount = dto.Items.Sum(i => i.Price),
            CreatedBy = Current.UserId,
            Items = dto.Items.Select(i => new ContractItem
            {
                InventoryId = i.InventoryId, Price = i.Price
            }).ToList(),
        };
        Db.Contracts.Add(c);
        await Db.SaveChangesAsync();
        await AuditAsync("create", "contract", c.Id);
        return Map(c);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ContractDto>> Update(Guid id, [FromBody] ContractUpsert dto)
    {
        var cid = await RequireCompanyAsync();
        var c = await Db.Contracts.Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (c == null) return NotFound();

        Enum.TryParse<CustomerType>(dto.CustomerType, true, out var ct);
        Enum.TryParse<RentalType>(dto.RentalType, true, out var rt);
        Enum.TryParse<RecurringDate>(dto.RecurringDate, true, out var rd);
        Enum.TryParse<ContractStatus>(dto.Status, true, out var st);

        c.ContractDate = dto.ContractDate; c.CustomerType = ct;
        c.CustomerId = dto.CustomerId; c.StartDate = dto.StartDate; c.EndDate = dto.EndDate;
        c.RentalType = rt; c.Prepayment = dto.Prepayment; c.Deposit = dto.Deposit;
        c.RecurringDate = rd; c.Note = dto.Note; c.Status = st;
        c.TotalAmount = dto.Items.Sum(i => i.Price);

        Db.ContractItems.RemoveRange(c.Items);
        c.Items = dto.Items.Select(i => new ContractItem
        {
            ContractId = c.Id, InventoryId = i.InventoryId, Price = i.Price
        }).ToList();

        await Db.SaveChangesAsync();
        await AuditAsync("update", "contract", c.Id);
        return Map(c);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var cid = await RequireCompanyAsync();
        var c = await Db.Contracts.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (c == null) return NotFound();
        c.IsDeleted = true; c.DeletedAt = DateTime.UtcNow; c.DeletedBy = Current.UserId;
        await Db.SaveChangesAsync();
        await AuditAsync("delete", "contract", c.Id);
        return Ok(new { ok = true });
    }
}
