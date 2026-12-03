namespace Erp.Finance;

public record LedgerResult(Guid? EntryId, string? Error)
{
    public bool Ok => EntryId is not null;
}

// Seam inside the finance service: invoices, payments and the internal ledger endpoint all post through it.
public interface ILedgerPosting
{
    /// <summary>Stages a balanced two-line journal entry on the current unit of work. Caller saves.</summary>
    Task<LedgerResult> StageAsync(string memo, string debitCode, string creditCode, decimal amount);
}
