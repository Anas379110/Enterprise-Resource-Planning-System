using Erp.Hr;
using Erp.Shared;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddErpDefaults();
builder.Services.AddDbContext<HrDbContext>(options => options.UseNpgsql(builder.Configuration.ConnectionString()));

var app = builder.Build();
app.UseErpDefaults("erp-hr");
await app.BootstrapAsync<HrDbContext>(db => db.Departments.Any(), Seeder.SeedIfEmpty);
app.Run();

public partial class Program { }
