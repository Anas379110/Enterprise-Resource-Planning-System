namespace Erp.Api.Infrastructure;

// Seam between modules: other modules ask for a balanced entry by account code
// and never touch Finance types.
public record LedgerResult(Guid? EntryId, string? Error)
{
    public bool Ok => EntryId is not null;
}

public interface ILedgerPosting
{
    /// <summary>Stages a balanced two-line journal entry on the current unit of work. Caller saves.</summary>
    Task<LedgerResult> StageAsync(string memo, string debitCode, string creditCode, decimal amount);
}
