using Erp.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Finance;

// Service-to-service only: requires a token with the Service role, and the gateway never routes /internal.
[ApiController]
[Route("internal")]
[Authorize(Policy = "Service")]
public class InternalController(FinanceDbContext db, Microsoft.Extensions.Caching.Distributed.IDistributedCache cache, ILedgerPosting ledger) : ControllerBase
{
    public record LedgerRequestBody(string IdempotencyKey, string Memo, string DebitCode, string CreditCode, decimal Amount);

    [HttpPost("ledger")]
    public async Task<IActionResult> Post(LedgerRequestBody request)
    {
        if (string.IsNullOrWhiteSpace(request.IdempotencyKey)) return BadRequest(new { error = "idempotency key is required" });
        if (request.Amount <= 0) return BadRequest(new { error = "amount must be positive" });
        var existing = await db.LedgerRequests.FirstOrDefaultAsync(l => l.IdempotencyKey == request.IdempotencyKey);
        if (existing is not null) return Ok(new { entryId = existing.EntryId, replayed = true });

        var posted = await ledger.StageAsync(request.Memo, request.DebitCode, request.CreditCode, request.Amount);
        if (!posted.Ok) return UnprocessableEntity(new { error = posted.Error });
        db.LedgerRequests.Add(new LedgerRequest { IdempotencyKey = request.IdempotencyKey, EntryId = posted.EntryId!.Value });
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // a concurrent retry with the same key won the race
            db.ChangeTracker.Clear();
            var winner = await db.LedgerRequests.FirstOrDefaultAsync(l => l.IdempotencyKey == request.IdempotencyKey);
            if (winner is not null) return Ok(new { entryId = winner.EntryId, replayed = true });
            throw;
        }
        await cache.RemoveAsync(CacheKeys.Dashboard);
        return Ok(new { entryId = posted.EntryId, replayed = false });
    }

    [HttpGet("summary")]
    public async Task<IActionResult> Summary()
    {
        var revenue = await db.JournalLines.Where(l => l.Account!.Type == AccountType.Revenue)
            .SumAsync(l => (decimal?)(l.Credit - l.Debit)) ?? 0m;
        var receivables = await db.Invoices.Where(i => i.Status == InvoiceStatus.Posted || i.Status == InvoiceStatus.PartiallyPaid)
            .Select(i => new { total = i.Lines.Sum(l => l.Quantity * l.UnitPrice), paid = i.Payments.Sum(p => (decimal?)p.Amount) ?? 0m })
            .SumAsync(i => (decimal?)(i.total - i.paid)) ?? 0m;
        return Ok(new { revenue, receivables });
    }
}
