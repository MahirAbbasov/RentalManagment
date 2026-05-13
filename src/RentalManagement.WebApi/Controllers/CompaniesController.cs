using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentalManagement.Application.Dtos;
using RentalManagement.Application.Interfaces;
using RentalManagement.Domain.Entities;
using RentalManagement.Infrastructure.Persistence;
using RentalManagement.WebApi.Common;

namespace RentalManagement.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/companies")]
public class CompaniesController : TenantControllerBase
{
    public CompaniesController(AppDbContext db, ICurrentUser current) : base(db, current) { }

    [HttpGet("mine")]
    public async Task<IEnumerable<CompanyDto>> Mine()
    {
        if (Current.UserId == null) return Enumerable.Empty<CompanyDto>();

        IQueryable<Company> q;
        if (Current.Role == "admin")
            q = Db.Companies;
        else
        {
            var ids = await Db.UserCompanyAccesses
                .Where(x => x.UserId == Current.UserId)
                .Select(x => x.CompanyId).ToListAsync();
            q = Db.Companies.Where(c => ids.Contains(c.Id));
        }

        return await q.OrderBy(c => c.Name)
            .Select(c => new CompanyDto(c.Id, c.Name, c.Tin, c.Address, c.Phone, c.Email, c.CreatedAt))
            .ToListAsync();
    }
}
