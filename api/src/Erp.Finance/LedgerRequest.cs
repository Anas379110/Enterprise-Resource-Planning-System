namespace Erp.Finance;

// One row per accepted internal posting request: replaying the same key returns the same entry.
public class LedgerRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string IdempotencyKey { get; set; } = "";
    public Guid EntryId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
