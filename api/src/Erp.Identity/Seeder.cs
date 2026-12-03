using Microsoft.EntityFrameworkCore;

namespace Erp.Identity;

// Fictional demo company: Lumina Woodworks. Passwords come from env only.
public static class Seeder
{
    private static string PasswordFromEnv(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } v
            ? v
            : Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));

    public static async Task SeedIfEmpty(IdentityDbContext db)
    {
        if (db.Users.Any()) return;
        
        var adminEmail = Environment.GetEnvironmentVariable("ADMIN_EMAIL") ?? "admin@luminawoodworks.example";
        var adminPassword = PasswordFromEnv("ADMIN_PASSWORD");
        var managerPassword = PasswordFromEnv("MANAGER_PASSWORD");
        db.Users.AddRange(
            new User { Email = adminEmail, PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword), FullName = "Maya Khoury", Role = UserRole.Admin },
            new User { Email = "manager@luminawoodworks.example", PasswordHash = BCrypt.Net.BCrypt.HashPassword(managerPassword), FullName = "Omar Haddad", Role = UserRole.Manager });

        await db.SaveChangesAsync();
    }
}
