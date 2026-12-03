using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Hr;

[ApiController]
[Route("api/v1/hr/lookups")]
[Authorize]
public class LookupsController(HrDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get() => Ok(new
    {
        departments = await db.Departments.OrderBy(d => d.Name).Select(d => new { d.Id, d.Name }).ToListAsync(),
        positions = await db.Positions.OrderBy(p => p.Title).Select(p => new { p.Id, name = p.Title, p.DepartmentId }).ToListAsync(),
        employees = await db.Employees.OrderBy(e => e.LastName).Select(e => new { e.Id, name = e.FirstName + " " + e.LastName }).ToListAsync(),
    });
}
