using Microsoft.EntityFrameworkCore;

namespace Erp.Inventory;

public static class Seeder
{
    public static async Task SeedIfEmpty(InventoryDbContext db)
    {
        if (db.Categories.Any()) return;
        // inventory
        var tables = new Category { Name = "Tables" };
        var chairs = new Category { Name = "Chairs" };
        var shelves = new Category { Name = "Shelving" };
        var mainWarehouse = new Warehouse { Name = "Main Warehouse", Location = "Industrial Zone B" };
        var showroom = new Warehouse { Name = "Showroom", Location = "City Center" };
        var oakTable = new Product { Sku = "TBL-OAK-120", Name = "Oak Dining Table 120cm", Category = tables, UnitPrice = 340m, ReorderLevel = 4 };
        var pineChair = new Product { Sku = "CHR-PNE-STD", Name = "Pine Chair", Category = chairs, UnitPrice = 65m, ReorderLevel = 12 };
        var wallShelf = new Product { Sku = "SHF-WAL-80", Name = "Wall Shelf 80cm", Category = shelves, UnitPrice = 48m, ReorderLevel = 6 };
        db.Categories.AddRange(tables, chairs, shelves);
        db.Warehouses.AddRange(mainWarehouse, showroom);
        db.Products.AddRange(oakTable, pineChair, wallShelf);
        db.StockLevels.AddRange(
            new StockLevel { Product = oakTable, Warehouse = mainWarehouse, Quantity = 9 },
            new StockLevel { Product = oakTable, Warehouse = showroom, Quantity = 2 },
            new StockLevel { Product = pineChair, Warehouse = mainWarehouse, Quantity = 30 },
            new StockLevel { Product = pineChair, Warehouse = showroom, Quantity = 10 },
            new StockLevel { Product = wallShelf, Warehouse = mainWarehouse, Quantity = 3 });
        var timberCo = new Supplier { Name = "Cedar Timber Co", Email = "sales@cedartimber.example" };
        var hardwareCo = new Supplier { Name = "Levant Hardware", Email = "orders@levanthardware.example" };
        db.Suppliers.AddRange(timberCo, hardwareCo);
        var po = new PurchaseOrder { Supplier = timberCo, Status = PurchaseOrderStatus.Sent };
        po.Lines.Add(new PurchaseOrderLine { PurchaseOrder = po, Product = oakTable, Quantity = 5, UnitCost = 210m });
        db.PurchaseOrders.Add(po);

        await db.SaveChangesAsync();
    }
}
