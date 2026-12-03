using Erp.Api.Data;
using Erp.Api.Modules.Finance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Api.Modules.Inventory;

[ApiController]
[Route("api/v1/inventory")]
[Authorize]
public class InventoryController(ErpDbContext db, Microsoft.Extensions.Caching.Distributed.IDistributedCache cache) : ControllerBase
{
    [HttpGet("products")]
    public async Task<IActionResult> Products() =>
        Ok(await db.Products.Include(p => p.Category).Include(p => p.StockLevels).ThenInclude(s => s.Warehouse)
            .Select(p => new { p.Id, p.Sku, p.Name, category = p.Category!.Name, p.UnitPrice, p.ReorderLevel,
                stock = p.StockLevels.Select(s => new { warehouse = s.Warehouse!.Name, s.Quantity }),
                totalStock = p.StockLevels.Sum(s => s.Quantity),
                lowStock = p.StockLevels.Sum(s => s.Quantity) <= p.ReorderLevel }).ToListAsync());

    [HttpGet("warehouses")]
    public async Task<IActionResult> Warehouses() =>
        Ok(await db.Warehouses.Include(w => w.StockLevels).ThenInclude(s => s.Product)
            .Select(w => new { w.Id, w.Name, w.Location,
                stock = w.StockLevels.Select(s => new { sku = s.Product!.Sku, s.Quantity }) }).ToListAsync());

    public record CreateProductRequest(string Sku, string Name, Guid CategoryId, decimal UnitPrice, int ReorderLevel);

    [HttpPost("products")]
    [Authorize(Policy = "ManagerUp")]
    public async Task<IActionResult> CreateProduct(CreateProductRequest request)
    {
        if (await db.Products.AnyAsync(p => p.Sku == request.Sku)) return Conflict(new { error = "sku already exists" });
        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId)) return BadRequest(new { error = "unknown category" });
        var product = new Product { Sku = request.Sku, Name = request.Name, CategoryId = request.CategoryId, UnitPrice = request.UnitPrice, ReorderLevel = request.ReorderLevel };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        await cache.RemoveAsync(Erp.Api.Infrastructure.CacheKeys.Dashboard);
        return Created($"/api/v1/inventory/products/{product.Id}", new { product.Id });
    }

    [HttpGet("purchase-orders")]
    public async Task<IActionResult> PurchaseOrders() =>
        Ok(await db.PurchaseOrders.Include(p => p.Supplier).Include(p => p.Lines).ThenInclude(l => l.Product)
            .Select(p => new { p.Id, supplier = p.Supplier!.Name, status = p.Status.ToString(), p.CreatedAt,
                lines = p.Lines.Select(l => new { sku = l.Product!.Sku, l.Quantity, l.UnitCost }), total = p.Total }).ToListAsync());

    public record CreatePurchaseOrderRequest(Guid SupplierId, List<CreatePurchaseOrderLineRequest> Lines);
    public record CreatePurchaseOrderLineRequest(Guid ProductId, int Quantity, decimal UnitCost);

    [HttpPost("purchase-orders")]
    [Authorize(Policy = "ManagerUp")]
    public async Task<IActionResult> CreatePurchaseOrder(CreatePurchaseOrderRequest request)
    {
        if (!await db.Suppliers.AnyAsync(s => s.Id == request.SupplierId)) return BadRequest(new { error = "unknown supplier" });
        if (request.Lines.Count == 0) return BadRequest(new { error = "at least one line is required" });
        foreach (var line in request.Lines)
            if (!await db.Products.AnyAsync(p => p.Id == line.ProductId)) return BadRequest(new { error = $"unknown product {line.ProductId}" });
        var po = new PurchaseOrder { SupplierId = request.SupplierId, Status = PurchaseOrderStatus.Sent };
        po.Lines.AddRange(request.Lines.Select(l => new PurchaseOrderLine { PurchaseOrder = po, ProductId = l.ProductId, Quantity = l.Quantity, UnitCost = l.UnitCost }));
        db.PurchaseOrders.Add(po);
        await db.SaveChangesAsync();
        await cache.RemoveAsync(Erp.Api.Infrastructure.CacheKeys.Dashboard);
        return Created($"/api/v1/inventory/purchase-orders/{po.Id}", new { po.Id });
    }

    // Receiving a PO is the cross-module transaction: stock movements and
    // levels in inventory plus a balanced journal entry in finance, atomically.
    [HttpPost("purchase-orders/{id:guid}/receive")]
    [Authorize(Policy = "ManagerUp")]
    public async Task<IActionResult> ReceivePurchaseOrder(Guid id, [FromQuery] Guid warehouseId)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var po = await db.PurchaseOrders.Include(p => p.Lines).FirstOrDefaultAsync(p => p.Id == id);
        if (po is null) return NotFound();
        if (po.Status == PurchaseOrderStatus.Received) return Conflict(new { error = "purchase order already received" });
        if (po.Status == PurchaseOrderStatus.Cancelled) return Conflict(new { error = "purchase order is cancelled" });
        if (!await db.Warehouses.AnyAsync(w => w.Id == warehouseId)) return BadRequest(new { error = "unknown warehouse" });

        foreach (var line in po.Lines)
        {
            var level = await db.StockLevels.FirstOrDefaultAsync(s => s.ProductId == line.ProductId && s.WarehouseId == warehouseId);
            if (level is null)
            {
                level = new StockLevel { ProductId = line.ProductId, WarehouseId = warehouseId, Quantity = 0 };
                db.StockLevels.Add(level);
            }
            level.ApplyMovement(line.Quantity);
            db.StockMovements.Add(new StockMovement { ProductId = line.ProductId, WarehouseId = warehouseId, Delta = line.Quantity, Reason = $"PO {id:N}" });
        }
        po.Status = PurchaseOrderStatus.Received;

        var inventoryAccount = await db.Accounts.FirstAsync(a => a.Code == "1200");
        var payableAccount = await db.Accounts.FirstAsync(a => a.Code == "2010");
        var entry = new JournalEntry { Memo = $"PO {id:N} received" };
        entry.Lines.Add(new JournalLine { JournalEntry = entry, AccountId = inventoryAccount.Id, Debit = po.Total, Credit = 0 });
        entry.Lines.Add(new JournalLine { JournalEntry = entry, AccountId = payableAccount.Id, Debit = 0, Credit = po.Total });
        db.JournalEntries.Add(entry);

        try
        {
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { error = "purchase order changed concurrently; retry" });
        }
        await cache.RemoveAsync(Erp.Api.Infrastructure.CacheKeys.Dashboard);
        return Ok(new { po.Id, status = po.Status.ToString(), journalEntryId = entry.Id });
    }
}
