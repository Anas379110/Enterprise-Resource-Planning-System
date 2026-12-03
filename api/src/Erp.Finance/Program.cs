using Erp.Finance;
using Erp.Shared;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddErpDefaults();
builder.Services.AddDbContext<FinanceDbContext>(options => options.UseNpgsql(builder.Configuration.ConnectionString()));
builder.Services.AddScoped<ILedgerPosting, LedgerPostingService>();

var app = builder.Build();
app.UseErpDefaults("erp-finance");
await app.BootstrapAsync<FinanceDbContext>(db => db.Accounts.Any(), Seeder.SeedIfEmpty, """
CREATE TABLE IF NOT EXISTS finance.ledger_requests (
    "Id" uuid PRIMARY KEY,
    "IdempotencyKey" text NOT NULL,
    "EntryId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL
);
CREATE UNIQUE INDEX IF NOT EXISTS ix_ledger_requests_key ON finance.ledger_requests ("IdempotencyKey");
""");
app.Run();

public partial class Program { }
