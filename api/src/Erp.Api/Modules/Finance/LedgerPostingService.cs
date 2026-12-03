using Erp.Api.Data;
using Erp.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Erp.Api.Modules.Finance;

public class LedgerPostingService(ErpDbContext db) : ILedgerPosting
{
    public async Task<LedgerResult> StageAsync(string memo, string debitCode, string creditCode, decimal amount)
    {
        var codes = new[] { debitCode, creditCode };
        var accounts = await db.Accounts.Where(a => codes.Contains(a.Code)).ToListAsync();
        var debit = accounts.FirstOrDefault(a => a.Code == debitCode);
        var credit = accounts.FirstOrDefault(a => a.Code == creditCode);
        if (debit is null) return new LedgerResult(null, $"ledger account {debitCode} is missing");
        if (credit is null) return new LedgerResult(null, $"ledger account {creditCode} is missing");

        var entry = new JournalEntry { Memo = memo };
        entry.Lines.Add(new JournalLine { JournalEntry = entry, AccountId = debit.Id, Debit = amount, Credit = 0 });
        entry.Lines.Add(new JournalLine { JournalEntry = entry, AccountId = credit.Id, Debit = 0, Credit = amount });
        if (!entry.IsBalanced) return new LedgerResult(null, "journal entry is not balanced");
        db.JournalEntries.Add(entry);
        return new LedgerResult(entry.Id, null);
    }
}
