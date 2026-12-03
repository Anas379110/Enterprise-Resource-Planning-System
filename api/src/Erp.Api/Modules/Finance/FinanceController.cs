using Erp.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Api.Modules.Finance;

[ApiController]
[Route("api/v1/finance")]
[Authorize]
public class FinanceController(ErpDbContext db, Microsoft.Extensions.Caching.Distributed.IDistributedCache cache) : ControllerBase
{
    [HttpGet("accounts")]
    public async Task<IActionResult> Accounts()
    {
        var balances = await db.JournalLines.GroupBy(l => l.AccountId)
            .Select(g => new { accountId = g.Key, balance = g.Sum(l => l.Debit) - g.Sum(l => l.Credit) }).ToListAsync();
        var accounts = await db.Accounts.ToListAsync();
        return Ok(accounts.Select(a => new { a.Id, a.Code, a.Name, type = a.Type.ToString(),
            balance = balances.FirstOrDefault(b => b.accountId == a.Id)?.balance ?? 0m }));
    }

    [HttpGet("invoices")]
    public async Task<IActionResult> Invoices() =>
        Ok(await db.Invoices.Include(i => i.Customer).Include(i => i.Lines).Include(i => i.Payments)
            .Select(i => new { i.Id, i.Number, customer = i.Customer!.Name, status = i.Status.ToString(),
                i.IssueDate, i.DueDate, total = i.Total, paid = i.Paid, balance = i.Balance }).ToListAsync());

    public record CreateInvoiceRequest(Guid CustomerId, DateOnly IssueDate, DateOnly DueDate, List<CreateInvoiceLineRequest> Lines);
    public record CreateInvoiceLineRequest(string Description, int Quantity, decimal UnitPrice);

    [HttpPost("invoices")]
    [Authorize(Policy = "ManagerUp")]
    public async Task<IActionResult> CreateInvoice(CreateInvoiceRequest request)
    {
        if (!await db.Customers.AnyAsync(c => c.Id == request.CustomerId)) return BadRequest(new { error = "unknown customer" });
        if (request.Lines.Count == 0) return BadRequest(new { error = "at least one line is required" });
        // Numbers come from a Postgres sequence, not a row count: two concurrent
        // creates can never draw the same number.
        var next = await db.Database.SqlQuery<long>($"SELECT nextval('finance.invoice_number_seq') AS \"Value\"").FirstAsync();
        var invoice = new Invoice { Number = $"INV-2026-{next:000}", CustomerId = request.CustomerId, IssueDate = request.IssueDate, DueDate = request.DueDate };
        invoice.Lines.AddRange(request.Lines.Select(l => new InvoiceLine { Invoice = invoice, Description = l.Description, Quantity = l.Quantity, UnitPrice = l.UnitPrice }));
        db.Invoices.Add(invoice);
        await db.SaveChangesAsync();
        await cache.RemoveAsync(Erp.Api.Infrastructure.CacheKeys.Dashboard);
        return Created($"/api/v1/finance/invoices/{invoice.Id}", new { invoice.Id, invoice.Number });
    }

    // Posting an invoice writes a balanced journal entry (AR debit, revenue credit).
    [HttpPost("invoices/{id:guid}/post")]
    [Authorize(Policy = "ManagerUp")]
    public async Task<IActionResult> PostInvoice(Guid id)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var invoice = await db.Invoices.Include(i => i.Lines).FirstOrDefaultAsync(i => i.Id == id);
        if (invoice is null) return NotFound();
        if (invoice.Status != InvoiceStatus.Draft) return Conflict(new { error = "only a draft invoice can be posted" });

        invoice.Status = InvoiceStatus.Posted;
        var receivables = await db.Accounts.FirstAsync(a => a.Code == "1300");
        var revenue = await db.Accounts.FirstAsync(a => a.Code == "4010");
        var entry = new JournalEntry { Memo = $"Invoice {invoice.Number} posted" };
        entry.Lines.Add(new JournalLine { JournalEntry = entry, AccountId = receivables.Id, Debit = invoice.Total, Credit = 0 });
        entry.Lines.Add(new JournalLine { JournalEntry = entry, AccountId = revenue.Id, Debit = 0, Credit = invoice.Total });
        db.JournalEntries.Add(entry);
        try
        {
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { error = "invoice changed concurrently; retry" });
        }
        await cache.RemoveAsync(Erp.Api.Infrastructure.CacheKeys.Dashboard);
        return Ok(new { invoice.Id, status = invoice.Status.ToString(), journalEntryId = entry.Id });
    }

    public record CreatePayment(decimal Amount, PaymentMethod Method);

    [HttpPost("invoices/{id:guid}/payments")]
    [Authorize(Policy = "ManagerUp")]
    public async Task<IActionResult> AddPayment(Guid id, CreatePayment request)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var invoice = await db.Invoices.Include(i => i.Payments).Include(i => i.Lines).FirstOrDefaultAsync(i => i.Id == id);
        if (invoice is null) return NotFound();
        if (invoice.Status is InvoiceStatus.Draft or InvoiceStatus.Cancelled) return Conflict(new { error = "invoice is not payable" });
        if (request.Amount <= 0) return BadRequest(new { error = "amount must be positive" });
        if (request.Amount > invoice.Balance) return Conflict(new { error = "payment exceeds the invoice balance" });

        var payment = new Payment { InvoiceId = id, Amount = request.Amount, Method = request.Method };
        db.Payments.Add(payment);
        invoice.Status = invoice.Balance - request.Amount == 0 ? InvoiceStatus.Paid : InvoiceStatus.PartiallyPaid;
        // Force the invoice row into the UPDATE so its xmin is checked even when
        // the status value is unchanged: two concurrent payments then conflict.
        db.Entry(invoice).Property(i => i.Status).IsModified = true;
        var bank = await db.Accounts.FirstAsync(a => a.Code == "1020");
        var receivables = await db.Accounts.FirstAsync(a => a.Code == "1300");
        var entry = new JournalEntry { Memo = $"Payment on {invoice.Number}" };
        entry.Lines.Add(new JournalLine { JournalEntry = entry, AccountId = bank.Id, Debit = request.Amount, Credit = 0 });
        entry.Lines.Add(new JournalLine { JournalEntry = entry, AccountId = receivables.Id, Debit = 0, Credit = request.Amount });
        db.JournalEntries.Add(entry);
        try
        {
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { error = "invoice changed concurrently; retry" });
        }
        await cache.RemoveAsync(Erp.Api.Infrastructure.CacheKeys.Dashboard);
        return Ok(new { payment.Id, invoiceStatus = invoice.Status.ToString() });
    }

    [HttpGet("journal-entries")]
    public async Task<IActionResult> JournalEntries() =>
        Ok(await db.JournalEntries.Include(j => j.Lines).ThenInclude(l => l.Account).OrderByDescending(j => j.At)
            .Select(j => new { j.Id, j.At, j.Memo, balanced = j.IsBalanced,
                lines = j.Lines.Select(l => new { account = l.Account!.Code + " " + l.Account.Name, l.Debit, l.Credit }) }).ToListAsync());
}
