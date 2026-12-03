using Erp.Inventory;
using Erp.Shared;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddErpDefaults();
builder.Services.AddDbContext<InventoryDbContext>(options => options.UseNpgsql(builder.Configuration.ConnectionString()));
builder.Services.AddHttpClient("finance", client =>
    {
        var url = builder.Configuration["FINANCE_URL"] ?? "http://localhost:5084";
        client.BaseAddress = new Uri(url.StartsWith("http") ? url : "https://" + url);
    });
builder.Services.AddHostedService<LedgerOutboxWorker>();

var app = builder.Build();
app.UseErpDefaults("erp-inventory");
await app.BootstrapAsync<InventoryDbContext>(db => db.Categories.Any(), Seeder.SeedIfEmpty, """
CREATE TABLE IF NOT EXISTS inventory.outbox_messages (
    "Id" uuid PRIMARY KEY,
    "IdempotencyKey" text NOT NULL,
    "Memo" text NOT NULL,
    "DebitCode" text NOT NULL,
    "CreditCode" text NOT NULL,
    "Amount" numeric(14,2) NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "ProcessedAt" timestamp with time zone NULL,
    "Attempts" integer NOT NULL,
    "LastError" text NULL
);
CREATE UNIQUE INDEX IF NOT EXISTS ix_outbox_key ON inventory.outbox_messages ("IdempotencyKey");
""");
app.Run();

public partial class Program { }
