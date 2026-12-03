using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Hr;

[ApiController]
[Route("internal")]
[Authorize(Policy = "Service")]
public class InternalController(HrDbContext db) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary() => Ok(new
    {
        headcount = await db.Employees.CountAsync(),
        pendingLeave = await db.LeaveRequests.CountAsync(l => l.Status == LeaveStatus.Pending),
    });
}
