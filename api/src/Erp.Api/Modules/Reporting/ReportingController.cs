using System.Text.Json;
using Erp.Api.Data;
using Erp.Api.Infrastructure;
using Erp.Api.Modules.Hr;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace Erp.Api.Modules.Reporting;

[ApiController]
[Route("api/v1/reporting")]
[Authorize]
public class ReportingController(ErpDbContext db, IDistributedCache cache) : ControllerBase
{
    private static readonly DistributedCacheEntryOptions CacheLifetime =
        new() { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60) };

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var cached = await cache.GetStringAsync(CacheKeys.Dashboard);
        if (cached is not null)
            return Content(cached, "application/json");

        var headcount = await db.Employees.CountAsync();
        var pendingLeave = await db.LeaveRequests.CountAsync(l => l.Status == LeaveStatus.Pending);
        var lowStock = await db.Products
            .Select(p => new { p.Sku, p.Name, total = p.StockLevels.Sum(s => (int?)s.Quantity) ?? 0, p.ReorderLevel })
            .Where(p => p.total <= p.ReorderLevel).ToListAsync();
        var revenue = await db.JournalLines.Where(l => l.Account!.Type == Modules.Finance.AccountType.Revenue)
            .SumAsync(l => (decimal?)(l.Credit - l.Debit)) ?? 0m;
        var receivables = await db.Invoices.Where(i => i.Status == Modules.Finance.InvoiceStatus.Posted || i.Status == Modules.Finance.InvoiceStatus.PartiallyPaid)
            .Select(i => new { total = i.Lines.Sum(l => l.Quantity * l.UnitPrice), paid = i.Payments.Sum(p => (decimal?)p.Amount) ?? 0m })
            .SumAsync(i => (decimal?)(i.total - i.paid)) ?? 0m;
        var recentMovements = await db.StockMovements.OrderByDescending(m => m.At).Take(10)
            .Join(db.Products, m => m.ProductId, p => p.Id, (m, p) => new { p.Sku, m.Delta, m.Reason, m.At }).ToListAsync();

        var payload = JsonSerializer.Serialize(new { headcount, pendingLeave, lowStock, revenue, receivables, recentMovements }, JsonOptions);
        await cache.SetStringAsync(CacheKeys.Dashboard, payload, CacheLifetime);
        return Content(payload, "application/json");
    }
}
