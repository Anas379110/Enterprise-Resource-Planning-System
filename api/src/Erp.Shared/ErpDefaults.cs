using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace Erp.Shared;

// Everything the services have in common: JWT validation with the shared signing secret,
// role policies, rate limiting, CORS, cache selection, health and swagger.
public static class ErpDefaults
{
    public const string ServiceRole = "Service";

    private static string Secret(IConfiguration config, bool isDevelopment)
    {
        var secret = config["JWT_SECRET"];
        if (string.IsNullOrEmpty(secret))
        {
            if (!isDevelopment) throw new InvalidOperationException("JWT_SECRET is required outside Development");
            secret = "dev-only-insecure-secret-change-me";
        }
        return secret.PadRight(32, '0');
    }

    public static void AddErpDefaults(this WebApplicationBuilder builder)
    {
        var config = builder.Configuration;
        builder.Services.AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
                options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
                options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
            });
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();

        var secret = Secret(config, builder.Environment.IsDevelopment());
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = config["JWT_ISSUER"] ?? "erp-api",
                    ValidateAudience = true,
                    ValidAudience = config["JWT_AUDIENCE"] ?? "erp-clients",
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                };
            });
        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("Admin", policy => policy.RequireRole("Admin"));
            options.AddPolicy("ManagerUp", policy => policy.RequireRole("Admin", "Manager"));
            options.AddPolicy("Service", policy => policy.RequireRole(ServiceRole));
        });

        builder.Services.AddRateLimiter(options =>
        {
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                RateLimitPartition.GetFixedWindowLimiter(ClientKey(context),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = config.GetValue("RATE_LIMIT_PER_MINUTE", 120), Window = TimeSpan.FromMinutes(1) }));
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            // Stricter window for credential endpoints: slows password guessing.
            options.AddPolicy("auth", context =>
                RateLimitPartition.GetFixedWindowLimiter(ClientKey(context),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
        });

        var frontendOrigin = config["FRONTEND_ORIGIN"] ?? "http://localhost:3000";
        builder.Services.AddCors(options =>
            options.AddDefaultPolicy(policy => policy.WithOrigins(frontendOrigin.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).AllowAnyHeader().AllowAnyMethod()));

        var redisConnection = config["REDIS_CONNECTION"];
        if (config["CACHE_MODE"] == "none")
            builder.Services.AddSingleton<IDistributedCache, NoCache>();
        else if (!string.IsNullOrEmpty(redisConnection))
            builder.Services.AddStackExchangeRedisCache(options => options.Configuration = redisConnection);
        else
            builder.Services.AddDistributedMemoryCache();
    }

    // Behind the gateway every request comes from the gateway address, so the client
    // identity for rate limiting is the first X-Forwarded-For value when present.
    private static string ClientKey(HttpContext context)
    {
        var forwarded = context.Request.Headers["X-Forwarded-For"].ToString();
        if (!string.IsNullOrWhiteSpace(forwarded)) return forwarded.Split(',')[0].Trim();
        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    public static void UseErpDefaults(this WebApplication app, string service)
    {
        app.UseCors();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseSwagger();
        app.UseSwaggerUI();
        app.MapControllers();
        app.MapGet("/api/v1/health", () => Results.Ok(new
        {
            status = "ok",
            service,
            startedAt = AppStart.At,
            uptimeSeconds = (int)(DateTime.UtcNow - AppStart.At).TotalSeconds
        })).AllowAnonymous();
    }

    // Either a full ConnectionStrings:DefaultConnection, or DB_HOST/DB_PORT/DB_NAME/DB_USER/DB_PASSWORD
    // so the password can be set as its own secret on the host.
    public static string ConnectionString(this IConfiguration config)
    {
        var full = config.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(full)) return full;
        var host = config["DB_HOST"];
        if (string.IsNullOrWhiteSpace(host))
            throw new InvalidOperationException("ConnectionStrings:DefaultConnection or DB_HOST is required");
        return new Npgsql.NpgsqlConnectionStringBuilder
        {
            Host = host,
            Port = int.TryParse(config["DB_PORT"], out var port) ? port : 5432,
            Database = config["DB_NAME"] ?? "postgres",
            Username = config["DB_USER"],
            Password = config["DB_PASSWORD"],
            SslMode = Npgsql.SslMode.Require,
            TrustServerCertificate = true,
            SearchPath = "public",
        }.ConnectionString;
    }

    /// <summary>Creates this service's own tables when its schema is empty, then seeds it.</summary>
    public static async Task BootstrapAsync<TContext>(this WebApplication app, Func<TContext, bool> hasSchema,
        Func<TContext, Task> seed, string? auxiliarySql = null) where TContext : DbContext
    {
        if (!app.Configuration.GetValue<bool>("APPLY_MIGRATIONS", false)) return;
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();
        // EnsureCreated skips a database that already holds unrelated tables (the free
        // Supabase project is shared), so probe our own schema and create it explicitly.
        var creator = db.GetService<Microsoft.EntityFrameworkCore.Storage.IDatabaseCreator>()
            as Microsoft.EntityFrameworkCore.Storage.RelationalDatabaseCreator;
        var exists = false;
        try { hasSchema(db); exists = true; }
        catch (Npgsql.PostgresException ex) when (ex.SqlState == "42P01" || ex.SqlState == "3F000") { }
        if (!exists) creator!.CreateTables();
        if (!string.IsNullOrEmpty(auxiliarySql)) await db.Database.ExecuteSqlRawAsync(auxiliarySql);
        if (app.Configuration.GetValue<bool>("SEED_DEMO_DATA", false))
            await seed(db);
    }

    /// <summary>Short-lived token one service presents to another. It carries only the Service role.</summary>
    public static string CreateServiceToken(IConfiguration config, string serviceName)
    {
        var secret = Secret(config, false);
        var creds = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: config["JWT_ISSUER"] ?? "erp-api",
            audience: config["JWT_AUDIENCE"] ?? "erp-clients",
            claims: new[] { new Claim(ClaimTypes.Name, serviceName), new Claim(ClaimTypes.Role, ServiceRole) },
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public static class AppStart { public static readonly DateTime At = DateTime.UtcNow; }
