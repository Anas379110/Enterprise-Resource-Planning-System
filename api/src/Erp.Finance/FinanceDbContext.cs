using Microsoft.EntityFrameworkCore;

namespace Erp.Finance;

// This service owns its own schema and nothing else.
public class FinanceDbContext(DbContextOptions<FinanceDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalLine> JournalLines => Set<JournalLine>();
    public DbSet<LedgerRequest> LedgerRequests => Set<LedgerRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(e =>
        {
            e.ToTable("accounts", "finance");
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Type).HasConversion<string>();
        });
        modelBuilder.Entity<Customer>(e => e.ToTable("customers", "finance"));
        modelBuilder.Entity<Invoice>(e =>
        {
            e.ToTable("invoices", "finance");
            e.Property(x => x.Version).IsRowVersion();
            e.HasIndex(x => x.Number).IsUnique();
            e.Property(x => x.Status).HasConversion<string>();
            e.Ignore(x => x.Total);
            e.Ignore(x => x.Paid);
            e.Ignore(x => x.Balance);
        });
        modelBuilder.Entity<InvoiceLine>(e =>
        {
            e.ToTable("invoice_lines", "finance");
            e.Property(x => x.UnitPrice).HasPrecision(14, 2);
        });
        modelBuilder.Entity<Payment>(e =>
        {
            e.ToTable("payments", "finance");
            e.Property(x => x.Amount).HasPrecision(14, 2);
            e.Property(x => x.Method).HasConversion<string>();
        });
        modelBuilder.Entity<JournalEntry>(e =>
        {
            e.ToTable("journal_entries", "finance");
            e.Ignore(x => x.IsBalanced);
        });
        modelBuilder.Entity<JournalLine>(e =>
        {
            e.ToTable("journal_lines", "finance");
            e.Property(x => x.Debit).HasPrecision(14, 2);
            e.Property(x => x.Credit).HasPrecision(14, 2);
        });
        modelBuilder.HasSequence<long>("invoice_number_seq", "finance");
        modelBuilder.Entity<LedgerRequest>(e =>
        {
            e.ToTable("ledger_requests", "finance");
            e.HasIndex(x => x.IdempotencyKey).IsUnique();
        });
    }
}
