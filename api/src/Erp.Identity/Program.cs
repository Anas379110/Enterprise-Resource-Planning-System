using Erp.Identity;
using Erp.Shared;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddErpDefaults();
builder.Services.AddDbContext<IdentityDbContext>(options => options.UseNpgsql(builder.Configuration.ConnectionString()));

var app = builder.Build();
app.UseErpDefaults("erp-identity");
await app.BootstrapAsync<IdentityDbContext>(db => db.Users.Any(), Seeder.SeedIfEmpty);
app.Run();

public partial class Program { }
