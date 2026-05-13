using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentalManagement.Application.Dtos;
using RentalManagement.Application.Interfaces;
using RentalManagement.Domain.Entities;
using RentalManagement.Infrastructure.Persistence;
using RentalManagement.WebApi.Common;

namespace RentalManagement.WebApi.Controllers;

[ApiController]
[Route("api/events")]
public class EventsController : TenantControllerBase
{
    public EventsController(AppDbContext db, ICurrentUser current) : base(db, current) { }

    private async Task<string> NextEventCodeAsync(Guid cid)
    {
        var year = DateTime.UtcNow.Year;
        var count = await Db.Events.IgnoreQueryFilters().CountAsync(e => e.CompanyId == cid);
        return $"E-{year}-{count + 1:D5}";
    }

    private static EventDto Map(Event e) => new(
        e.Id, e.EventCode, e.InventoryId, e.EventType, e.EventDate,
        e.Description, e.ResponsiblePerson, e.Note, e.CreatedAt, e.IsDeleted);

    /// <summary>GET /api/events/types — fixed list of allowed event types (Azerbaijani).</summary>
    [HttpGet("types")]
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public IEnumerable<string> Types() => ReferenceData.EventTypes;

    [HttpGet]
    public async Task<IEnumerable<EventDto>> List([FromQuery] bool include_deleted = false)
    {
        var cid = await RequireCompanyAsync();
        var q = Db.Events.IgnoreQueryFilters().Where(x => x.CompanyId == cid);
        if (!include_deleted) q = q.Where(x => !x.IsDeleted);
        return (await q.OrderByDescending(x => x.EventDate).ToListAsync()).Select(Map);
    }

    [HttpPost]
    public async Task<ActionResult<EventDto>> Create([FromBody] EventUpsert dto)
    {
        var cid = await RequireCompanyAsync();

        // Validate that the inventory belongs to the same company
        var invExists = await Db.Inventories.AnyAsync(i => i.Id == dto.InventoryId && i.CompanyId == cid);
        if (!invExists) return BadRequest(new { detail = "Seçilmiş inventar mövcud deyil" });

        var e = new Event
        {
            CompanyId = cid,
            EventCode = await NextEventCodeAsync(cid),
            InventoryId = dto.InventoryId,
            EventType = dto.EventType,
            EventDate = dto.EventDate,
            Description = dto.Description,
            ResponsiblePerson = dto.ResponsiblePerson,
            Note = dto.Note,
            CreatedBy = Current.UserId,
        };
        Db.Events.Add(e);
        await Db.SaveChangesAsync();
        await AuditAsync("create", "event", e.Id);
        return Map(e);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<EventDto>> Update(Guid id, [FromBody] EventUpsert dto)
    {
        var cid = await RequireCompanyAsync();

        var invExists = await Db.Inventories.AnyAsync(i => i.Id == dto.InventoryId && i.CompanyId == cid);
        if (!invExists) return BadRequest(new { detail = "Seçilmiş inventar mövcud deyil" });

        var e = await Db.Events.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (e == null) return NotFound();

        e.InventoryId = dto.InventoryId;
        e.EventType = dto.EventType;
        e.EventDate = dto.EventDate;
        e.Description = dto.Description;
        e.ResponsiblePerson = dto.ResponsiblePerson;
        e.Note = dto.Note;
        await Db.SaveChangesAsync();
        await AuditAsync("update", "event", e.Id);
        return Map(e);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var cid = await RequireCompanyAsync();
        var e = await Db.Events.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (e == null) return NotFound();
        e.IsDeleted = true;
        e.DeletedAt = DateTime.UtcNow;
        e.DeletedBy = Current.UserId;
        await Db.SaveChangesAsync();
        await AuditAsync("delete", "event", e.Id);
        return Ok(new { ok = true });
    }
}
