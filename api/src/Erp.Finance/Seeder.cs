using Microsoft.EntityFrameworkCore;

namespace Erp.Finance;

public static class Seeder
{
    public static async Task SeedIfEmpty(FinanceDbContext db)
    {
        if (db.Accounts.Any()) return;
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

