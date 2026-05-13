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
[Route("api/legal-entities")]
public class LegalEntitiesController : TenantControllerBase
{
    public LegalEntitiesController(AppDbContext db, ICurrentUser current) : base(db, current) { }

    private static LegalEntityDto Map(LegalEntity l) => new(
        l.Id, l.Name, l.Tin, l.Director, l.Mobile, l.Email, l.Address, l.BankDetails,
        l.Classification.ToString().ToLowerInvariant(), l.CreatedAt);

    [HttpGet]
    public async Task<IEnumerable<LegalEntityDto>> List()
    {
        var cid = await RequireCompanyAsync();
        return (await Db.LegalEntities.Where(x => x.CompanyId == cid)
            .OrderByDescending(x => x.CreatedAt).ToListAsync()).Select(Map);
    }

    [HttpPost]
    public async Task<ActionResult<LegalEntityDto>> Create([FromBody] LegalEntityUpsert dto)
    {
        var cid = await RequireCompanyAsync();
        Enum.TryParse<LegalClassification>(dto.Classification, true, out var cls);
        var l = new LegalEntity
        {
            CompanyId = cid, Name = dto.Name, Tin = dto.Tin, Director = dto.Director,
            Mobile = dto.Mobile, Email = dto.Email, Address = dto.Address,
            BankDetails = dto.BankDetails, Classification = cls, CreatedBy = Current.UserId,
        };
        Db.LegalEntities.Add(l);
        await Db.SaveChangesAsync();
        await AuditAsync("create", "legal_entity", l.Id);
        return Map(l);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<LegalEntityDto>> Update(Guid id, [FromBody] LegalEntityUpsert dto)
    {
        var cid = await RequireCompanyAsync();
        var l = await Db.LegalEntities.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (l == null) return NotFound();
        Enum.TryParse<LegalClassification>(dto.Classification, true, out var cls);

        l.Name = dto.Name; l.Tin = dto.Tin; l.Director = dto.Director;
        l.Mobile = dto.Mobile; l.Email = dto.Email; l.Address = dto.Address;
        l.BankDetails = dto.BankDetails; l.Classification = cls;
        await Db.SaveChangesAsync();
        await AuditAsync("update", "legal_entity", l.Id);
        return Map(l);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var cid = await RequireCompanyAsync();
        var l = await Db.LegalEntities.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (l == null) return NotFound();
        l.IsDeleted = true; l.DeletedAt = DateTime.UtcNow; l.DeletedBy = Current.UserId;
        await Db.SaveChangesAsync();
        await AuditAsync("delete", "legal_entity", l.Id);
        return Ok(new { ok = true });
    }
}
