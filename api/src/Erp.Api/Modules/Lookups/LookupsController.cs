using Erp.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Api.Modules.Lookups;

[ApiController]
[Route("api/v1/lookups")]
[Authorize]
public class LookupsController(ErpDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get() => Ok(new
    {
        departments = await db.Departments.OrderBy(d => d.Name).Select(d => new { d.Id, d.Name }).ToListAsync(),
        positions = await db.Positions.OrderBy(p => p.Title).Select(p => new { p.Id, name = p.Title, p.DepartmentId }).ToListAsync(),
        employees = await db.Employees.OrderBy(e => e.LastName).Select(e => new { e.Id, name = e.FirstName + " " + e.LastName }).ToListAsync(),
        categories = await db.Categories.OrderBy(c => c.Name).Select(c => new { c.Id, c.Name }).ToListAsync(),
        products = await db.Products.OrderBy(p => p.Name).Select(p => new { p.Id, name = p.Sku + " " + p.Name, p.UnitPrice }).ToListAsync(),
        suppliers = await db.Suppliers.OrderBy(s => s.Name).Select(s => new { s.Id, s.Name }).ToListAsync(),
        customers = await db.Customers.OrderBy(c => c.Name).Select(c => new { c.Id, c.Name }).ToListAsync(),
    });
}
