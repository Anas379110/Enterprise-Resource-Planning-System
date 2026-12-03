using Erp.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Api.Modules.Identity;

[ApiController]
[Route("api/v1/users")]
[Authorize(Policy = "Admin")]
public class UsersController(ErpDbContext db) : ControllerBase
{
    public record CreateUser(string Email, string Password, string FullName, UserRole Role);

    [HttpGet]
    public async Task<IActionResult> List() =>
        Ok(await db.Users.Select(u => new { u.Id, u.Email, u.FullName, Role = u.Role.ToString(), u.CreatedAt }).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Create(CreateUser request)
    {
        if (await db.Users.AnyAsync(u => u.Email == request.Email))
            return Conflict(new { error = "email already registered" });
        var user = new User { Email = request.Email, PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password), FullName = request.FullName, Role = request.Role };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return Created($"/api/v1/users/{user.Id}", new { user.Id, user.Email, user.FullName, Role = user.Role.ToString() });
    }
}
