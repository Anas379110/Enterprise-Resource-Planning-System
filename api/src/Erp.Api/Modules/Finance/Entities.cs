namespace Erp.Api.Modules.Finance;

public enum AccountType { Asset, Liability, Equity, Revenue, Expense }

public class Account
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public AccountType Type { get; set; }
}

public class Customer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public List<Invoice> Invoices { get; set; } = new();
}

public enum InvoiceStatus { Draft, Posted, PartiallyPaid, Paid, Cancelled }

public class Invoice
{
    public Guid Id { get; set; } = Guid.NewGuid();
    // Postgres xmin concurrency token: concurrent posts/payments conflict loudly
    // instead of double-posting or overpaying.
    public uint Version { get; set; }
    public string Number { get; set; } = "";
    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    public List<InvoiceLine> Lines { get; set; } = new();
    public List<Payment> Payments { get; set; } = new();

    public decimal Total => Lines.Sum(l => l.Quantity * l.UnitPrice);
    public decimal Paid => Payments.Sum(p => p.Amount);
    public decimal Balance => Total - Paid;
}

public class InvoiceLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }
    public string Description { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public enum PaymentMethod { BankTransfer, Cash, Card }

public class Payment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
}

public class JournalEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime At { get; set; } = DateTime.UtcNow;
    public string Memo { get; set; } = "";
    public List<JournalLine> Lines { get; set; } = new();

    public bool IsBalanced => Lines.Sum(l => l.Debit) == Lines.Sum(l => l.Credit);
}

public class JournalLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid JournalEntryId { get; set; }
    public JournalEntry? JournalEntry { get; set; }
    public Guid AccountId { get; set; }
    public Account? Account { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
}
