using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Erp.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Erp.Api.Modules.Identity;

[ApiController]
[Route("api/v1/auth")]
public class AuthController(ErpDbContext db, IConfiguration config) : ControllerBase
{
    public record LoginRequest(string Email, string Password);

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return Unauthorized(new { error = "invalid credentials" });

        var secret = (config["JWT_SECRET"] ?? "dev-only-insecure-secret-change-me").PadRight(32, '0');
        var creds = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: config["JWT_ISSUER"] ?? "erp-api",
            audience: config["JWT_AUDIENCE"] ?? "erp-clients",
            claims: new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
                new Claim("name", user.FullName),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
            },
            expires: DateTime.UtcNow.AddHours(12),
            signingCredentials: creds);
        return Ok(new { token = new JwtSecurityTokenHandler().WriteToken(token), user = new { user.FullName, role = user.Role.ToString() } });
    }
}
