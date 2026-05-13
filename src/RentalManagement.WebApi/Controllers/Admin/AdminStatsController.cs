using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentalManagement.Application.Dtos;
using RentalManagement.Application.Interfaces;
using RentalManagement.Infrastructure.Persistence;
using RentalManagement.WebApi.Common;

namespace RentalManagement.WebApi.Controllers.Admin;

[Authorize(Policy = "AdminOnly")]
[ApiController]
[Route("api/admin/stats")]
public class AdminStatsController : TenantControllerBase
{
    public AdminStatsController(AppDbContext db, ICurrentUser current) : base(db, current) { }

    [HttpGet]
    public async Task<AdminStatsDto> Get()
    {
        var totalUsers = await Db.Users.CountAsync();
        var totalCompanies = await Db.Companies.CountAsync();

        var now = DateTime.UtcNow;
        var day = now.AddDays(-1);
        var month = now.AddDays(-30);
        var year = now.AddDays(-365);

        var dau = await Db.AuditLogs.Where(a => a.Action == "login" && a.At >= day)
            .Select(a => a.UserId).Distinct().CountAsync();
        var mau = await Db.AuditLogs.Where(a => a.Action == "login" && a.At >= month)
            .Select(a => a.UserId).Distinct().CountAsync();
        var yau = await Db.AuditLogs.Where(a => a.Action == "login" && a.At >= year)
            .Select(a => a.UserId).Distinct().CountAsync();

        // last 30 daily counts
        var raw = await Db.AuditLogs.Where(a => a.Action == "login" && a.At >= month)
            .ToListAsync();
        var series = Enumerable.Range(0, 30)
            .Select(i =>
            {
                var d = DateTime.UtcNow.Date.AddDays(-(29 - i));
                var c = raw.Count(a => a.At.Date == d);
                return new DailyCount(d.ToString("yyyy-MM-dd"), c);
            }).ToList();

        return new AdminStatsDto(totalUsers, totalCompanies, dau, mau, yau, series);
    }
}
