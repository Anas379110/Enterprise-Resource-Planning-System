using Erp.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Api.Modules.Hr;

[ApiController]
[Route("api/v1/hr")]
[Authorize]
public class HrController(ErpDbContext db, Microsoft.Extensions.Caching.Distributed.IDistributedCache cache) : ControllerBase
{
    [HttpGet("departments")]
    public async Task<IActionResult> Departments() =>
        Ok(await db.Departments.Include(d => d.Positions).Include(d => d.Employees)
            .Select(d => new { d.Id, d.Name, positions = d.Positions.Count, employees = d.Employees.Count }).ToListAsync());

    [HttpGet("employees")]
    public async Task<IActionResult> Employees() =>
        Ok(await db.Employees.Include(e => e.Department).Include(e => e.Position)
            .Select(e => new { e.Id, e.FirstName, e.LastName, e.Email, e.HireDate, e.Salary,
                department = e.Department!.Name, position = e.Position!.Title }).ToListAsync());

    public record CreateEmployeeRequest(string FirstName, string LastName, string Email, DateOnly HireDate, decimal Salary, Guid DepartmentId, Guid PositionId);

    [HttpPost("employees")]
    [Authorize(Policy = "ManagerUp")]
    public async Task<IActionResult> CreateEmployee(CreateEmployeeRequest request)
    {
        if (!await db.Departments.AnyAsync(d => d.Id == request.DepartmentId)) return BadRequest(new { error = "unknown department" });
        if (!await db.Positions.AnyAsync(p => p.Id == request.PositionId)) return BadRequest(new { error = "unknown position" });
        var employee = new Employee { FirstName = request.FirstName, LastName = request.LastName, Email = request.Email, HireDate = request.HireDate, Salary = request.Salary, DepartmentId = request.DepartmentId, PositionId = request.PositionId };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        await cache.RemoveAsync(Erp.Api.Infrastructure.CacheKeys.Dashboard);
        return Created($"/api/v1/hr/employees/{employee.Id}", new { employee.Id });
    }

    [HttpGet("leave-requests")]
    public async Task<IActionResult> LeaveRequests([FromQuery] LeaveStatus? status)
    {
        var query = db.LeaveRequests.Include(l => l.Employee).AsQueryable();
        if (status.HasValue) query = query.Where(l => l.Status == status.Value);
        return Ok(await query.Select(l => new { l.Id, employee = l.Employee!.FirstName + " " + l.Employee.LastName,
            type = l.Type.ToString(), status = l.Status.ToString(), l.StartDate, l.EndDate, l.Reason }).ToListAsync());
    }

    public record CreateLeaveRequest(Guid EmployeeId, LeaveType Type, DateOnly StartDate, DateOnly EndDate, string? Reason);

    [HttpPost("leave-requests")]
    public async Task<IActionResult> CreateLeave(CreateLeaveRequest request)
    {
        if (request.EndDate < request.StartDate) return BadRequest(new { error = "end date before start date" });
        var employee = await db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Id == request.EmployeeId);
        if (employee is null) return BadRequest(new { error = "unknown employee" });
        // Managers and admins file leave for anyone; staff only for their own employee record.
        if (!User.IsInRole("Admin") && !User.IsInRole("Manager"))
        {
            var email = User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Email)?.Value
                        ?? User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
            if (email is null || !string.Equals(email, employee.Email, StringComparison.OrdinalIgnoreCase))
                return Forbid();
        }
        var leave = new LeaveRequest { EmployeeId = request.EmployeeId, Type = request.Type, StartDate = request.StartDate, EndDate = request.EndDate, Reason = request.Reason };
        db.LeaveRequests.Add(leave);
        await db.SaveChangesAsync();
        await cache.RemoveAsync(Erp.Api.Infrastructure.CacheKeys.Dashboard);
        return Created($"/api/v1/hr/leave-requests/{leave.Id}", new { leave.Id });
    }

    [HttpPost("leave-requests/{id:guid}/approve")]
    [Authorize(Policy = "ManagerUp")]
    public async Task<IActionResult> ApproveLeave(Guid id)
    {
        var leave = await db.LeaveRequests.FindAsync(id);
        if (leave is null) return NotFound();
        try { leave.Approve(); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
        await db.SaveChangesAsync();
        await cache.RemoveAsync(Erp.Api.Infrastructure.CacheKeys.Dashboard);
        return Ok(new { leave.Id, status = leave.Status.ToString() });
    }

    [HttpPost("leave-requests/{id:guid}/reject")]
    [Authorize(Policy = "ManagerUp")]
    public async Task<IActionResult> RejectLeave(Guid id)
    {
        var leave = await db.LeaveRequests.FindAsync(id);
        if (leave is null) return NotFound();
        try { leave.Reject(); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
        await db.SaveChangesAsync();
        await cache.RemoveAsync(Erp.Api.Infrastructure.CacheKeys.Dashboard);
        return Ok(new { leave.Id, status = leave.Status.ToString() });
    }
}
