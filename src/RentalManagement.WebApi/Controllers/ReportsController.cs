using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentalManagement.Application.Dtos;
using RentalManagement.Application.Interfaces;
using RentalManagement.Domain.Enums;
using RentalManagement.Infrastructure.Persistence;
using RentalManagement.WebApi.Common;

namespace RentalManagement.WebApi.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : TenantControllerBase
{
    public ReportsController(AppDbContext db, ICurrentUser current) : base(db, current) { }

    [HttpGet("pnl")]
    public async Task<PnlDto> Pnl()
    {
        var cid = await RequireCompanyAsync();
        var income = await Db.Payments.Where(x => x.CompanyId == cid).SumAsync(x => (decimal?)x.Amount) ?? 0m;
        var expense = await Db.Expenses.Where(x => x.CompanyId == cid).SumAsync(x => (decimal?)x.Amount) ?? 0m;
        return new PnlDto(income, expense, income - expense);
    }

    [HttpGet("by-cash-register")]
    public async Task<IEnumerable<CashRegisterReport>> ByCashRegister()
    {
        var cid = await RequireCompanyAsync();
        var regs = await Db.CashRegisters.Where(x => x.CompanyId == cid).ToListAsync();
        var inc = await Db.Payments.Where(x => x.CompanyId == cid)
            .GroupBy(x => x.CashRegisterId)
            .Select(g => new { Id = g.Key, Sum = g.Sum(p => p.Amount) }).ToListAsync();
        var exp = await Db.Expenses.Where(x => x.CompanyId == cid)
            .GroupBy(x => x.CashRegisterId)
            .Select(g => new { Id = g.Key, Sum = g.Sum(p => p.Amount) }).ToListAsync();

        return regs.Select(r =>
        {
            var i = inc.FirstOrDefault(x => x.Id == r.Id)?.Sum ?? 0m;
            var e = exp.FirstOrDefault(x => x.Id == r.Id)?.Sum ?? 0m;
            return new CashRegisterReport(r.Id, r.Name, r.Currency.ToString(), i, e, i - e);
        }).ToList();
    }

    [HttpGet("by-expense-type")]
    public async Task<IEnumerable<ExpenseTypeReport>> ByExpenseType()
    {
        var cid = await RequireCompanyAsync();
        var types = await Db.ExpenseTypes.Where(x => x.CompanyId == cid).ToListAsync();
        var sums = await Db.Expenses.Where(x => x.CompanyId == cid)
            .GroupBy(x => x.ExpenseTypeId)
            .Select(g => new { Id = g.Key, Sum = g.Sum(p => p.Amount) }).ToListAsync();
        return types.Select(t => new ExpenseTypeReport(t.Id, t.Name,
            sums.FirstOrDefault(s => s.Id == t.Id)?.Sum ?? 0m)).ToList();
    }

    [HttpGet("cash-flow")]
    public async Task<IEnumerable<CashFlowRow>> CashFlow()
    {
        var cid = await RequireCompanyAsync();
        var payments = await Db.Payments.Where(x => x.CompanyId == cid).ToListAsync();
        var expenses = await Db.Expenses.Where(x => x.CompanyId == cid).ToListAsync();

        var months = Enumerable.Range(0, 12).Select(i => DateTime.UtcNow.AddMonths(-(11 - i)))
            .Select(d => new DateOnly(d.Year, d.Month, 1)).ToList();

        return months.Select(m =>
        {
            var inSum = payments.Where(p => p.PaymentDate.Year == m.Year && p.PaymentDate.Month == m.Month).Sum(p => p.Amount);
            var outSum = expenses.Where(e => e.ExpenseDate.Year == m.Year && e.ExpenseDate.Month == m.Month).Sum(e => e.Amount);
            return new CashFlowRow($"{m.Year:D4}-{m.Month:D2}", inSum, outSum, inSum - outSum);
        }).ToList();
    }

    [HttpGet("balance")]
    public async Task<BalanceDto> Balance()
    {
        var cid = await RequireCompanyAsync();
        var assets = await Db.Inventories.Where(x => x.CompanyId == cid).SumAsync(x => (decimal?)x.Value) ?? 0m;
        var income = await Db.Payments.Where(x => x.CompanyId == cid).SumAsync(x => (decimal?)x.Amount) ?? 0m;
        var expense = await Db.Expenses.Where(x => x.CompanyId == cid).SumAsync(x => (decimal?)x.Amount) ?? 0m;
        var contracts = await Db.Contracts.Where(x => x.CompanyId == cid).SumAsync(x => (decimal?)x.TotalAmount) ?? 0m;
        var prepay = await Db.Contracts.Where(x => x.CompanyId == cid).SumAsync(x => (decimal?)x.Prepayment) ?? 0m;
        var receivables = contracts - prepay - income;
        return new BalanceDto(assets, income, expense, receivables);
    }

    [HttpGet("tax")]
    public async Task<TaxDto> Tax([FromQuery] decimal rate = 0.20m)
    {
        var cid = await RequireCompanyAsync();
        var income = await Db.Payments.Where(x => x.CompanyId == cid).SumAsync(x => (decimal?)x.Amount) ?? 0m;
        var expense = await Db.Expenses.Where(x => x.CompanyId == cid).SumAsync(x => (decimal?)x.Amount) ?? 0m;
        var profit = income - expense;
        var tax = profit > 0 ? Math.Round(profit * rate, 2) : 0m;
        return new TaxDto(income, expense, profit, rate, tax);
    }

    [HttpGet("customer-ranking")]
    public async Task<IEnumerable<CustomerRankDto>> CustomerRanking()
    {
        var cid = await RequireCompanyAsync();
        var contracts = await Db.Contracts.Where(x => x.CompanyId == cid).ToListAsync();

        var grouped = contracts
            .GroupBy(c => new { c.CustomerType, c.CustomerId })
            .Select(g => new
            {
                Type = g.Key.CustomerType,
                Id = g.Key.CustomerId,
                Count = g.Count(),
                Total = g.Sum(x => x.TotalAmount),
            }).OrderByDescending(x => x.Total).ToList();

        var indMap = await Db.Individuals.Where(x => x.CompanyId == cid)
            .ToDictionaryAsync(x => x.Id, x => $"{x.FirstName} {x.LastName}");
        var legalMap = await Db.LegalEntities.Where(x => x.CompanyId == cid)
            .ToDictionaryAsync(x => x.Id, x => x.Name);

        return grouped.Select(g =>
        {
            var name = g.Type == CustomerType.Individual
                ? indMap.GetValueOrDefault(g.Id, "—")
                : legalMap.GetValueOrDefault(g.Id, "—");
            return new CustomerRankDto(g.Type.ToString().ToLowerInvariant(), g.Id, name, g.Count, g.Total);
        }).ToList();
    }

    [HttpGet("inventory-roi")]
    public async Task<IEnumerable<InventoryRoiDto>> InventoryRoi()
    {
        var cid = await RequireCompanyAsync();
        var invs = await Db.Inventories.Where(x => x.CompanyId == cid).ToListAsync();
        var items = await Db.ContractItems.Include(x => x.Contract)
            .Where(x => x.Contract.CompanyId == cid).ToListAsync();
        var expenses = await Db.Expenses.Where(x => x.CompanyId == cid).ToListAsync();

        return invs.Select(inv =>
        {
            var rev = items.Where(x => x.InventoryId == inv.Id).Sum(x => x.Price);
            var exp = expenses.Where(e => e.InventoryId == inv.Id).Sum(e => e.Amount);
            var profit = rev - exp;
            var roi = inv.Value > 0 ? Math.Round(profit / inv.Value, 4) : 0m;
            return new InventoryRoiDto(inv.Id, inv.Code, inv.Name, inv.Value, rev, exp, profit, roi);
        }).OrderByDescending(x => x.Profit).ToList();
    }

    [HttpGet("seasonal")]
    public async Task<IEnumerable<SeasonalRow>> Seasonal()
    {
        var cid = await RequireCompanyAsync();
        var contracts = await Db.Contracts.Where(x => x.CompanyId == cid).ToListAsync();
        return Enumerable.Range(1, 12).Select(m => new SeasonalRow($"{m:D2}",
            contracts.Count(c => c.ContractDate.Month == m))).ToList();
    }

    [HttpGet("late-interest")]
    public async Task<IEnumerable<LateInterestDto>> LateInterest([FromQuery] decimal rate = 0.001m)
    {
        var cid = await RequireCompanyAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var contracts = await Db.Contracts
            .Where(x => x.CompanyId == cid && x.Status == ContractStatus.Active && x.EndDate < today)
            .ToListAsync();

        var result = new List<LateInterestDto>();
        foreach (var c in contracts)
        {
            var paid = await Db.Payments.Where(p => p.ContractId == c.Id)
                .SumAsync(p => (decimal?)p.Amount) ?? 0m;
            var debt = c.TotalAmount - c.Prepayment - paid;
            if (debt <= 0) continue;
            var days = today.DayNumber - c.EndDate.DayNumber;
            var interest = Math.Round(debt * rate * days, 2);
            result.Add(new LateInterestDto(c.Id, c.ContractNumber, c.EndDate, days, debt, interest));
        }
        return result;
    }

    [HttpGet("upcoming-payments")]
    public async Task<IEnumerable<UpcomingPaymentDto>> Upcoming([FromQuery] int days = 7)
    {
        var cid = await RequireCompanyAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var until = today.AddDays(days);
        return await Db.Contracts
            .Where(x => x.CompanyId == cid && x.Status == ContractStatus.Active
                       && x.EndDate >= today && x.EndDate <= until)
            .OrderBy(x => x.EndDate)
            .Select(x => new UpcomingPaymentDto(x.Id, x.ContractNumber, x.EndDate, x.TotalAmount))
            .ToListAsync();
    }

    [HttpGet("overdue")]
    public async Task<IEnumerable<OverdueDto>> Overdue()
    {
        var cid = await RequireCompanyAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var contracts = await Db.Contracts
            .Where(x => x.CompanyId == cid && x.Status == ContractStatus.Active && x.EndDate < today)
            .ToListAsync();

        var result = new List<OverdueDto>();
        foreach (var c in contracts)
        {
            var paid = await Db.Payments.Where(p => p.ContractId == c.Id)
                .SumAsync(p => (decimal?)p.Amount) ?? 0m;
            var debt = c.TotalAmount - c.Prepayment - paid;
            if (debt <= 0) continue;
            result.Add(new OverdueDto(c.Id, c.ContractNumber, c.EndDate, debt));
        }
        return result;
    }
}
