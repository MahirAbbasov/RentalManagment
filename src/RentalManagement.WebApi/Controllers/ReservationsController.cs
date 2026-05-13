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
[Route("api/reservations")]
public class ReservationsController : TenantControllerBase
{
    public ReservationsController(AppDbContext db, ICurrentUser current) : base(db, current) { }

    private async Task<string> NextReservationCodeAsync(Guid cid)
    {
        var year = DateTime.UtcNow.Year;
        var count = await Db.Reservations.IgnoreQueryFilters().CountAsync(c => c.CompanyId == cid);
        return $"R-{year}-{count + 1:D5}";
    }

    private static ReservationDto Map(Reservation r) => new(
        r.Id, r.ReservationCode, r.CustomerType.ToString().ToLowerInvariant(),
        r.CustomerId, r.InventoryId, r.ReservationDate, r.DurationDays,
        r.ProposedAmount, r.Note, r.CreatedAt, r.IsDeleted);

    [HttpGet]
    public async Task<IEnumerable<ReservationDto>> List([FromQuery] bool include_deleted = false)
    {
        var cid = await RequireCompanyAsync();
        var q = Db.Reservations.IgnoreQueryFilters().Where(x => x.CompanyId == cid);
        if (!include_deleted) q = q.Where(x => !x.IsDeleted);
        return (await q.OrderByDescending(x => x.ReservationDate).ToListAsync()).Select(Map);
    }

    [HttpPost]
    public async Task<ActionResult<ReservationDto>> Create([FromBody] ReservationUpsert dto)
    {
        var cid = await RequireCompanyAsync();
        Enum.TryParse<CustomerType>(dto.CustomerType, true, out var ct);
        var r = new Reservation
        {
            CompanyId = cid, ReservationCode = await NextReservationCodeAsync(cid),
            CustomerType = ct, CustomerId = dto.CustomerId, InventoryId = dto.InventoryId,
            ReservationDate = dto.ReservationDate, DurationDays = dto.DurationDays,
            ProposedAmount = dto.ProposedAmount, Note = dto.Note,
            CreatedBy = Current.UserId,
        };
        Db.Reservations.Add(r);
        await Db.SaveChangesAsync();
        await AuditAsync("create", "reservation", r.Id);
        return Map(r);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ReservationDto>> Update(Guid id, [FromBody] ReservationUpsert dto)
    {
        var cid = await RequireCompanyAsync();
        var r = await Db.Reservations.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (r == null) return NotFound();
        Enum.TryParse<CustomerType>(dto.CustomerType, true, out var ct);
        r.CustomerType = ct; r.CustomerId = dto.CustomerId; r.InventoryId = dto.InventoryId;
        r.ReservationDate = dto.ReservationDate; r.DurationDays = dto.DurationDays;
        r.ProposedAmount = dto.ProposedAmount; r.Note = dto.Note;
        await Db.SaveChangesAsync();
        await AuditAsync("update", "reservation", r.Id);
        return Map(r);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var cid = await RequireCompanyAsync();
        var r = await Db.Reservations.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (r == null) return NotFound();
        r.IsDeleted = true; r.DeletedAt = DateTime.UtcNow; r.DeletedBy = Current.UserId;
        await Db.SaveChangesAsync();
        await AuditAsync("delete", "reservation", r.Id);
        return Ok(new { ok = true });
    }
}
