using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentalManagement.Application.Dtos;
using RentalManagement.Application.Interfaces;
using RentalManagement.Domain.Entities;
using RentalManagement.Infrastructure.Persistence;
using RentalManagement.WebApi.Common;
using System.Text.Json;

namespace RentalManagement.WebApi.Controllers;

[ApiController]
[Route("api/inventory")]
public class InventoryController : TenantControllerBase
{
    public InventoryController(AppDbContext db, ICurrentUser current) : base(db, current) { }

    private static List<string> ReadPhotos(string json)
    {
        try { return JsonSerializer.Deserialize<List<string>>(json) ?? new(); }
        catch { return new(); }
    }

    private static InventoryDto Map(Inventory i) => new(
        i.Id, i.Code, i.Name, i.CategoryId, i.Value, i.Details,
        ReadPhotos(i.PhotosJson), i.CreatedAt, i.IsDeleted);

    [HttpGet]
    public async Task<IEnumerable<InventoryDto>> List([FromQuery] bool include_deleted = false)
    {
        var cid = await RequireCompanyAsync();
        var q = Db.Inventories.IgnoreQueryFilters().Where(x => x.CompanyId == cid);
        if (!include_deleted) q = q.Where(x => !x.IsDeleted);
        return (await q.OrderByDescending(x => x.CreatedAt).ToListAsync()).Select(Map);
    }

    [HttpGet("{id:guid}/summary")]
    public async Task<ActionResult<InventorySummaryDto>> Summary(Guid id)
    {
        var cid = await RequireCompanyAsync();
        var contracts = await Db.Contracts.Where(c => c.CompanyId == cid)
            .Include(c => c.Items).ToListAsync();
        var contractIds = contracts.Where(c => c.Items.Any(i => i.InventoryId == id))
            .Select(c => c.Id).ToList();

        var payments = await Db.Payments
            .Where(p => p.CompanyId == cid && contractIds.Contains(p.ContractId))
            .SumAsync(p => (decimal?)p.Amount) ?? 0m;
        var expenses = await Db.Expenses
            .Where(e => e.CompanyId == cid && e.InventoryId == id)
            .SumAsync(e => (decimal?)e.Amount) ?? 0m;

        var rented = contracts.SelectMany(c => c.Items)
            .Where(i => i.InventoryId == id).Sum(i => i.Price);

        return new InventorySummaryDto(contractIds.Count, rented, payments, expenses, payments - expenses);
    }

    [HttpGet("{id:guid}/contracts")]
    public async Task<IEnumerable<object>> Contracts(Guid id)
    {
        var cid = await RequireCompanyAsync();
        var contracts = await Db.Contracts.Where(c => c.CompanyId == cid)
            .Include(c => c.Items).Where(c => c.Items.Any(i => i.InventoryId == id))
            .OrderByDescending(c => c.ContractDate).ToListAsync();
        return contracts.Select(c => new
        {
            id = c.Id, c.ContractNumber, c.ContractDate, c.CustomerType, c.CustomerId,
            c.StartDate, c.EndDate, c.TotalAmount,
            status = c.Status.ToString().ToLowerInvariant(),
        });
    }

    [HttpGet("{id:guid}/expenses")]
    public async Task<IEnumerable<ExpenseDto>> Expenses(Guid id)
    {
        var cid = await RequireCompanyAsync();
        return await Db.Expenses
            .Where(e => e.CompanyId == cid && e.InventoryId == id)
            .OrderByDescending(e => e.ExpenseDate)
            .Select(e => new ExpenseDto(e.Id, e.ExpenseDate, e.InventoryId, e.ExpenseTypeId,
                e.Amount, e.CashRegisterId, e.Note, e.CreatedAt))
            .ToListAsync();
    }

    [HttpGet("{id:guid}/events")]
    public async Task<IEnumerable<EventDto>> Events(Guid id)
    {
        var cid = await RequireCompanyAsync();
        var list = await Db.Events
            .Where(e => e.CompanyId == cid && e.InventoryId == id)
            .OrderByDescending(e => e.EventDate)
            .ToListAsync();
        return list.Select(e => new EventDto(e.Id, e.EventCode, e.InventoryId, e.EventType,
            e.EventDate, e.Description, e.ResponsiblePerson, e.Note, e.CreatedAt, e.IsDeleted));
    }

    [HttpPost]
    public async Task<ActionResult<InventoryDto>> Create([FromBody] InventoryUpsert dto)
    {
        var cid = await RequireCompanyAsync();
        var inv = new Inventory
        {
            CompanyId = cid, Code = dto.Code, Name = dto.Name, CategoryId = dto.CategoryId,
            Value = dto.Value, Details = dto.Details,
            PhotosJson = JsonSerializer.Serialize(dto.Photos ?? new List<string>()),
            CreatedBy = Current.UserId,
        };
        Db.Inventories.Add(inv);
        await Db.SaveChangesAsync();
        await AuditAsync("create", "inventory", inv.Id);
        return Map(inv);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<InventoryDto>> Update(Guid id, [FromBody] InventoryUpsert dto)
    {
        var cid = await RequireCompanyAsync();
        var inv = await Db.Inventories.IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (inv == null) return NotFound();
        inv.Code = dto.Code; inv.Name = dto.Name; inv.CategoryId = dto.CategoryId;
        inv.Value = dto.Value; inv.Details = dto.Details;
        if (dto.Photos != null) inv.PhotosJson = JsonSerializer.Serialize(dto.Photos);
        await Db.SaveChangesAsync();
        await AuditAsync("update", "inventory", inv.Id);
        return Map(inv);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var cid = await RequireCompanyAsync();
        var inv = await Db.Inventories.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (inv == null) return NotFound();
        inv.IsDeleted = true; inv.DeletedAt = DateTime.UtcNow; inv.DeletedBy = Current.UserId;
        await Db.SaveChangesAsync();
        await AuditAsync("delete", "inventory", inv.Id);
        return Ok(new { ok = true });
    }
}
