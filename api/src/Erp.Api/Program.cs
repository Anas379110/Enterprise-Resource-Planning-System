using System.Text;
using System.Threading.RateLimiting;
using Erp.Api.Data;
using Erp.Api.Seed;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
// Either a full ConnectionStrings:DefaultConnection, or DB_HOST/DB_PORT/DB_NAME/DB_USER/DB_PASSWORD
// so the password can be set as its own secret on the host.
string ResolveConnectionString()
{
    var full = builder.Configuration.GetConnectionString("DefaultConnection");
    if (!string.IsNullOrWhiteSpace(full)) return full;
    var host = builder.Configuration["DB_HOST"];
    if (string.IsNullOrWhiteSpace(host))
        throw new InvalidOperationException("ConnectionStrings:DefaultConnection or DB_HOST is required");
    return new Npgsql.NpgsqlConnectionStringBuilder
    {
        Host = host,
        Port = int.TryParse(builder.Configuration["DB_PORT"], out var port) ? port : 5432,
        Database = builder.Configuration["DB_NAME"] ?? "postgres",
        Username = builder.Configuration["DB_USER"],
        Password = builder.Configuration["DB_PASSWORD"],
        SslMode = Npgsql.SslMode.Require,
        TrustServerCertificate = true,
        SearchPath = "public",
    }.ConnectionString;
}
builder.Services.AddDbContext<ErpDbContext>(options => options.UseNpgsql(ResolveConnectionString()));
builder.Services.AddScoped<Erp.Api.Infrastructure.ILedgerPosting, Erp.Api.Modules.Finance.LedgerPostingService>();

var jwtSecret = builder.Configuration["JWT_SECRET"];
if (string.IsNullOrEmpty(jwtSecret))
{
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException("JWT_SECRET is required outside Development");
    jwtSecret = "dev-only-insecure-secret-change-me";
}
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["JWT_ISSUER"] ?? "erp-api",
            ValidateAudience = true,
            ValidAudience = builder.Configuration["JWT_AUDIENCE"] ?? "erp-clients",
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret.PadRight(32, '0'))),
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Admin", policy => policy.RequireRole("Admin"));
    options.AddPolicy("ManagerUp", policy => policy.RequireRole("Admin", "Manager"));
});

builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = builder.Configuration.GetValue("RATE_LIMIT_PER_MINUTE", 120), Window = TimeSpan.FromMinutes(1) }));
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    // Stricter window for credential endpoints: slows password guessing.
    options.AddPolicy("auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

var frontendOrigin = builder.Configuration["FRONTEND_ORIGIN"] ?? "http://localhost:3000";
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy => policy.WithOrigins(frontendOrigin).AllowAnyHeader().AllowAnyMethod()));

var redisConnection = builder.Configuration["REDIS_CONNECTION"];
if (builder.Configuration["CACHE_MODE"] == "none")
    builder.Services.AddSingleton<Microsoft.Extensions.Caching.Distributed.IDistributedCache, Erp.Api.Infrastructure.NoCache>();
else if (!string.IsNullOrEmpty(redisConnection))
    builder.Services.AddStackExchangeRedisCache(options => options.Configuration = redisConnection);
else
    builder.Services.AddDistributedMemoryCache();

var app = builder.Build();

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
    service = "erp-platform-api",
    startedAt = AppStart.At,
    uptimeSeconds = (int)(DateTime.UtcNow - AppStart.At).TotalSeconds
})).AllowAnonymous();

if (app.Configuration.GetValue<bool>("APPLY_MIGRATIONS", false))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
    // v1 skeleton: schema created directly; EF migrations land with the CI toolchain pass
        // EnsureCreated skips a database that already holds unrelated tables (the free
        // Supabase project is shared), so probe our own schema and create it explicitly.
        var creator = db.GetService<Microsoft.EntityFrameworkCore.Storage.IDatabaseCreator>()
            as Microsoft.EntityFrameworkCore.Storage.RelationalDatabaseCreator;
        var hasSchema = false;
        try { hasSchema = db.Users.Any(); hasSchema = true; }
        catch (Npgsql.PostgresException ex) when (ex.SqlState == "42P01" || ex.SqlState == "3F000") { }
        if (!hasSchema) creator!.CreateTables();
    if (app.Configuration.GetValue<bool>("SEED_DEMO_DATA", false))
        await DemoSeeder.SeedIfEmpty(db);
}

app.Run();

public static class AppStart { public static readonly DateTime At = DateTime.UtcNow; }

public partial class Program { }
