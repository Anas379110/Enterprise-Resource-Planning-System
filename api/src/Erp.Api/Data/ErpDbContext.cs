using Erp.Api.Modules.Finance;
using Erp.Api.Modules.Hr;
using Erp.Api.Modules.Identity;
using Erp.Api.Modules.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp.Api.Data;

// One physical context, one schema per module. Module entities live in their
// own namespaces; architecture tests keep modules from reaching across.
public class ErpDbContext(DbContextOptions<ErpDbContext> options) : DbContext(options)
{
    // identity
    public DbSet<User> Users => Set<User>();
    // hr
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    // inventory
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<StockLevel> StockLevels => Set<StockLevel>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();
    // finance
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalLine> JournalLines => Set<JournalLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("users", "identity");
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Role).HasConversion<string>();
        });
        modelBuilder.Entity<Department>(e => e.ToTable("departments", "hr"));
        modelBuilder.Entity<Position>(e => e.ToTable("positions", "hr"));
        modelBuilder.Entity<Employee>(e =>
        {
            e.ToTable("employees", "hr");
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.Salary).HasPrecision(14, 2);
        });
        modelBuilder.Entity<LeaveRequest>(e =>
        {
            e.ToTable("leave_requests", "hr");
            e.Property(x => x.Type).HasConversion<string>();
            e.Property(x => x.Status).HasConversion<string>();
        });
        modelBuilder.Entity<Category>(e => e.ToTable("categories", "inventory"));
        modelBuilder.Entity<Product>(e =>
        {
            e.ToTable("products", "inventory");
            e.HasIndex(x => x.Sku).IsUnique();
            e.Property(x => x.UnitPrice).HasPrecision(14, 2);
        });
        modelBuilder.Entity<Warehouse>(e => e.ToTable("warehouses", "inventory"));
        modelBuilder.Entity<StockLevel>(e =>
        {
            e.ToTable("stock_levels", "inventory");
            e.HasIndex(x => new { x.ProductId, x.WarehouseId }).IsUnique();
        });
        modelBuilder.Entity<StockMovement>(e => e.ToTable("stock_movements", "inventory"));
        modelBuilder.Entity<Supplier>(e => e.ToTable("suppliers", "inventory"));
        modelBuilder.HasSequence<long>("invoice_number_seq", "finance");
        modelBuilder.Entity<PurchaseOrder>(e =>
        {
            e.ToTable("purchase_orders", "inventory");
            e.Property(x => x.Version).IsRowVersion();
            e.Property(x => x.Status).HasConversion<string>();
            e.Ignore(x => x.Total);
        });
        modelBuilder.Entity<PurchaseOrderLine>(e =>
        {
            e.ToTable("purchase_order_lines", "inventory");
            e.Property(x => x.UnitCost).HasPrecision(14, 2);
        });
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
    }
}
