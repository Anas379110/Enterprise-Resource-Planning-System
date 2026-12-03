namespace Erp.Api.Modules.Inventory;

public class Category
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public List<Product> Products { get; set; } = new();
}

public class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }
    public decimal UnitPrice { get; set; }
    public int ReorderLevel { get; set; }
    public List<StockLevel> StockLevels { get; set; } = new();
}

public class Warehouse
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Location { get; set; } = "";
    public List<StockLevel> StockLevels { get; set; } = new();
}

public class StockLevel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public Guid WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public int Quantity { get; set; }

    public void ApplyMovement(int delta)
    {
        if (Quantity + delta < 0)
            throw new InvalidOperationException("Stock cannot go below zero");
        Quantity += delta;
    }
}

public class StockMovement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProductId { get; set; }
    public Guid WarehouseId { get; set; }
    public int Delta { get; set; }
    public string Reason { get; set; } = "";
    public DateTime At { get; set; } = DateTime.UtcNow;
}

public class Supplier
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public List<PurchaseOrder> PurchaseOrders { get; set; } = new();
}

public enum PurchaseOrderStatus { Draft, Sent, Received, Cancelled }

public class PurchaseOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    // Mapped to the Postgres xmin system column: EF includes it in the WHERE of
    // every update, so a concurrent double-receive fails instead of duplicating.
    public uint Version { get; set; }
    public Guid SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Draft;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<PurchaseOrderLine> Lines { get; set; } = new();

    public decimal Total => Lines.Sum(l => l.Quantity * l.UnitCost);
}

public class PurchaseOrderLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PurchaseOrderId { get; set; }
    public PurchaseOrder? PurchaseOrder { get; set; }
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public int Quantity { get; set; }
    public decimal UnitCost { get; set; }
}
