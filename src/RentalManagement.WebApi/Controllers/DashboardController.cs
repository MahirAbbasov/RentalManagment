using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentalManagement.Application.Dtos;
using RentalManagement.Application.Interfaces;
using RentalManagement.Domain.Enums;
using RentalManagement.Infrastructure.Persistence;
using RentalManagement.WebApi.Common;

namespace RentalManagement.WebApi.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController : TenantControllerBase
{
    public DashboardController(AppDbContext db, ICurrentUser current) : base(db, current) { }

    [HttpGet]
    public async Task<UserDashboardDto> Get()
    {
        var cid = await RequireCompanyAsync();
        var totalInventory = await Db.Inventories.CountAsync(x => x.CompanyId == cid);
        var totalContracts = await Db.Contracts.CountAsync(x => x.CompanyId == cid);
        var activeContracts = await Db.Contracts.CountAsync(x => x.CompanyId == cid && x.Status == ContractStatus.Active);
        var totalPayments = await Db.Payments.Where(x => x.CompanyId == cid).SumAsync(x => (decimal?)x.Amount) ?? 0m;
        var totalExpenses = await Db.Expenses.Where(x => x.CompanyId == cid).SumAsync(x => (decimal?)x.Amount) ?? 0m;
        var totalReservations = await Db.Reservations.CountAsync(x => x.CompanyId == cid);
        return new UserDashboardDto(totalInventory, totalContracts, activeContracts,
            totalPayments, totalExpenses, totalPayments - totalExpenses, totalReservations);
    }
}
