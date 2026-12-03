using Erp.Api.Data;
using Erp.Api.Modules.Finance;
using Erp.Api.Modules.Hr;
using Erp.Api.Modules.Identity;
using Erp.Api.Modules.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp.Api.Seed;

// Fictional demo company: Lumina Woodworks, a small furniture maker.
// All people, suppliers and customers are invented; no real data.
public static class DemoSeeder
{
    // No password is hard-coded. Without the env var a random one is used, so the
    // account exists but nobody can sign in until the host sets a real secret.
    private static string PasswordFromEnv(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } v
            ? v
            : Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));

    public static async Task SeedIfEmpty(ErpDbContext db)
    {
        if (db.Users.Any()) return;

        // identity (admin credentials come from env, never hard-coded)
        var adminEmail = Environment.GetEnvironmentVariable("ADMIN_EMAIL") ?? "admin@luminawoodworks.example";
        var adminPassword = PasswordFromEnv("ADMIN_PASSWORD");
        var managerPassword = PasswordFromEnv("MANAGER_PASSWORD");
        db.Users.AddRange(
            new User { Email = adminEmail, PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword), FullName = "Maya Khoury", Role = UserRole.Admin },
            new User { Email = "manager@luminawoodworks.example", PasswordHash = BCrypt.Net.BCrypt.HashPassword(managerPassword), FullName = "Omar Haddad", Role = UserRole.Manager });

        // hr
        var production = new Department { Name = "Production" };
        var sales = new Department { Name = "Sales" };
        var financeDept = new Department { Name = "Finance" };
        var carpenter = new Position { Title = "Carpenter", Department = production };
        var woodFinisher = new Position { Title = "Wood Finisher", Department = production };
        var salesRep = new Position { Title = "Sales Representative", Department = sales };
        var accountant = new Position { Title = "Accountant", Department = financeDept };
        var employees = new[]
        {
            new Employee { FirstName = "Karim", LastName = "Nasser", Email = "karim.nasser@luminawoodworks.example", HireDate = new DateOnly(2023, 3, 1), Salary = 1450m, Department = production, Position = carpenter },
            new Employee { FirstName = "Lina", LastName = "Awad", Email = "lina.awad@luminawoodworks.example", HireDate = new DateOnly(2024, 1, 15), Salary = 1280m, Department = production, Position = woodFinisher },
            new Employee { FirstName = "Sami", LastName = "Farah", Email = "sami.farah@luminawoodworks.example", HireDate = new DateOnly(2022, 9, 5), Salary = 1600m, Department = sales, Position = salesRep },
            new Employee { FirstName = "Rana", LastName = "Deeb", Email = "rana.deeb@luminawoodworks.example", HireDate = new DateOnly(2023, 6, 20), Salary = 1700m, Department = financeDept, Position = accountant },
        };
        db.Departments.AddRange(production, sales, financeDept);
        db.Positions.AddRange(carpenter, woodFinisher, salesRep, accountant);
        db.Employees.AddRange(employees);
        db.LeaveRequests.AddRange(
            new LeaveRequest { Employee = employees[1], Type = LeaveType.Annual, StartDate = new DateOnly(2026, 12, 21), EndDate = new DateOnly(2026, 12, 25), Reason = "Family visit" },
            new LeaveRequest { Employee = employees[2], Type = LeaveType.Sick, StartDate = new DateOnly(2026, 12, 8), EndDate = new DateOnly(2026, 12, 9) });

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

        // finance: minimal chart of accounts
        var cash = new Account { Code = "1010", Name = "Cash on hand", Type = AccountType.Asset };
        var bank = new Account { Code = "1020", Name = "Bank account", Type = AccountType.Asset };
        var inventoryAsset = new Account { Code = "1200", Name = "Inventory", Type = AccountType.Asset };
        var receivables = new Account { Code = "1300", Name = "Accounts receivable", Type = AccountType.Asset };
        var payables = new Account { Code = "2010", Name = "Accounts payable", Type = AccountType.Liability };
        var revenue = new Account { Code = "4010", Name = "Sales revenue", Type = AccountType.Revenue };
        var cogs = new Account { Code = "5010", Name = "Cost of goods sold", Type = AccountType.Expense };
        db.Accounts.AddRange(cash, bank, inventoryAsset, receivables, payables, revenue, cogs);
        var cafe = new Customer { Name = "Blue Door Cafe", Email = "hello@bluedoorcafe.example" };
        var office = new Customer { Name = "Meridian Offices", Email = "admin@meridianoffices.example" };
        db.Customers.AddRange(cafe, office);
        var inv = new Invoice { Number = "INV-2026-001", Customer = cafe, Status = InvoiceStatus.Posted, IssueDate = new DateOnly(2026, 11, 20), DueDate = new DateOnly(2026, 12, 20) };
        inv.Lines.Add(new InvoiceLine { Invoice = inv, Description = "Pine Chair x12", Quantity = 12, UnitPrice = 65m });
        inv.Lines.Add(new InvoiceLine { Invoice = inv, Description = "Oak Dining Table x2", Quantity = 2, UnitPrice = 340m });
        db.Invoices.Add(inv);
        db.Payments.Add(new Payment { Invoice = inv, Amount = 500m, Method = PaymentMethod.BankTransfer });
        var je = new JournalEntry { Memo = "Invoice INV-2026-001 posted" };
        je.Lines.Add(new JournalLine { JournalEntry = je, Account = receivables, Debit = inv.Total, Credit = 0 });
        je.Lines.Add(new JournalLine { JournalEntry = je, Account = revenue, Debit = 0, Credit = inv.Total });
        db.JournalEntries.Add(je);

        await db.SaveChangesAsync();
        // Align the invoice-number sequence with the seeded INV-2026-001 so the
        // first API-created invoice draws INV-2026-002, not a duplicate.
        await db.Database.ExecuteSqlAsync($"SELECT setval('finance.invoice_number_seq', 1)");
    }
}
