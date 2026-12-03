using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Inventory;

[ApiController]
[Route("internal")]
[Authorize(Policy = "Service")]
public class InternalController(InventoryDbContext db) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary()
    {
        var lowStock = await db.Products
            .Select(p => new { p.Sku, p.Name, total = p.StockLevels.Sum(s => (int?)s.Quantity) ?? 0, p.ReorderLevel })
            .Where(p => p.total <= p.ReorderLevel).ToListAsync();
        var recentMovements = await db.StockMovements.OrderByDescending(m => m.At).Take(10)
            .Join(db.Products, m => m.ProductId, p => p.Id, (m, p) => new { p.Sku, m.Delta, m.Reason, m.At }).ToListAsync();
        var pendingLedger = await db.Outbox.CountAsync(o => o.ProcessedAt == null);
        return Ok(new { lowStock, recentMovements, pendingLedger });
    }
}
