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
[Route("api/individuals")]
public class IndividualsController : TenantControllerBase
{
    public IndividualsController(AppDbContext db, ICurrentUser current) : base(db, current) { }

    private static IndividualDto Map(Individual i) => new(
        i.Id, i.FirstName, i.LastName, i.FatherName, i.Fin, i.IdCardSerial, i.Mobile,
        i.Email, i.Address, i.Status.ToString().ToLowerInvariant(),
        i.Group.ToString().ToLowerInvariant(), i.CreatedAt);

    [HttpGet]
    public async Task<IEnumerable<IndividualDto>> List()
    {
        var cid = await RequireCompanyAsync();
        return (await Db.Individuals.Where(x => x.CompanyId == cid)
            .OrderByDescending(x => x.CreatedAt).ToListAsync()).Select(Map);
    }

    [HttpPost]
    public async Task<ActionResult<IndividualDto>> Create([FromBody] IndividualUpsert dto)
    {
        var cid = await RequireCompanyAsync();
        Enum.TryParse<IndividualStatus>(dto.Status, true, out var status);
        Enum.TryParse<IndividualGroup>(dto.Group, true, out var group);

        var i = new Individual
        {
            CompanyId = cid,
            FirstName = dto.FirstName, LastName = dto.LastName, FatherName = dto.FatherName,
            Fin = dto.Fin, IdCardSerial = dto.IdCardSerial, Mobile = dto.Mobile,
            Email = dto.Email, Address = dto.Address, Status = status, Group = group,
            CreatedBy = Current.UserId,
        };
        Db.Individuals.Add(i);
        await Db.SaveChangesAsync();
        await AuditAsync("create", "individual", i.Id);
        return Map(i);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<IndividualDto>> Update(Guid id, [FromBody] IndividualUpsert dto)
    {
        var cid = await RequireCompanyAsync();
        var i = await Db.Individuals.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (i == null) return NotFound();
        Enum.TryParse<IndividualStatus>(dto.Status, true, out var status);
        Enum.TryParse<IndividualGroup>(dto.Group, true, out var group);

        i.FirstName = dto.FirstName; i.LastName = dto.LastName; i.FatherName = dto.FatherName;
        i.Fin = dto.Fin; i.IdCardSerial = dto.IdCardSerial; i.Mobile = dto.Mobile;
        i.Email = dto.Email; i.Address = dto.Address; i.Status = status; i.Group = group;
        await Db.SaveChangesAsync();
        await AuditAsync("update", "individual", i.Id);
        return Map(i);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var cid = await RequireCompanyAsync();
        var i = await Db.Individuals.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == cid);
        if (i == null) return NotFound();
        i.IsDeleted = true; i.DeletedAt = DateTime.UtcNow; i.DeletedBy = Current.UserId;
        await Db.SaveChangesAsync();
        await AuditAsync("delete", "individual", i.Id);
        return Ok(new { ok = true });
    }
}
