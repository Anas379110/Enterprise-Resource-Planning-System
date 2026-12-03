using Microsoft.EntityFrameworkCore;

namespace Erp.Inventory;

// This service owns its own schema and nothing else.
public class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<StockLevel> StockLevels => Set<StockLevel>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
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
        modelBuilder.Entity<OutboxMessage>(e =>
        {
            e.ToTable("outbox_messages", "inventory");
            e.HasIndex(x => x.IdempotencyKey).IsUnique();
            e.Property(x => x.Amount).HasPrecision(14, 2);
        });
    }
}
