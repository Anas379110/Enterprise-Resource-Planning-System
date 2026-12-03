using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Inventory;

[ApiController]
[Route("api/v1/inventory/lookups")]
[Authorize]
public class LookupsController(InventoryDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get() => Ok(new
    {
        categories = await db.Categories.OrderBy(c => c.Name).Select(c => new { c.Id, c.Name }).ToListAsync(),
        products = await db.Products.OrderBy(p => p.Name).Select(p => new { p.Id, name = p.Sku + " " + p.Name, p.UnitPrice }).ToListAsync(),
        suppliers = await db.Suppliers.OrderBy(s => s.Name).Select(s => new { s.Id, s.Name }).ToListAsync(),
    });
}
