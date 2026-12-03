using System.Net.Http.Json;
using Erp.Shared;
using Microsoft.EntityFrameworkCore;

namespace Erp.Inventory;

// A ledger request waiting to be delivered to the finance service.
public class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string IdempotencyKey { get; set; } = "";
    public string Memo { get; set; } = "";
    public string DebitCode { get; set; } = "";
    public string CreditCode { get; set; } = "";
    public decimal Amount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
    public int Attempts { get; set; }
    public string? LastError { get; set; }
}

public class LedgerOutboxWorker(IServiceScopeFactory scopes, IHttpClientFactory http, IConfiguration config, ILogger<LedgerOutboxWorker> log) : BackgroundService
{
    private const int MaxAttempts = 50;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await DeliverPendingAsync(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogWarning(ex, "outbox pass failed"); }
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task DeliverPendingAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
        var pending = await db.Outbox.Where(o => o.ProcessedAt == null && o.Attempts < MaxAttempts)
            .OrderBy(o => o.CreatedAt).Take(20).ToListAsync(ct);
        if (pending.Count == 0) return;

        var client = http.CreateClient("finance");
        foreach (var message in pending)
        {
            message.Attempts++;
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "/internal/ledger")
                {
                    Content = JsonContent.Create(new { message.IdempotencyKey, message.Memo, message.DebitCode, message.CreditCode, message.Amount })
                };
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ErpDefaults.CreateServiceToken(config, "erp-inventory"));
                using var response = await client.SendAsync(request, ct);
                if (response.IsSuccessStatusCode) { message.ProcessedAt = DateTime.UtcNow; message.LastError = null; }
                else message.LastError = $"finance answered {(int)response.StatusCode}";
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                message.LastError = ex.Message.Length > 200 ? ex.Message[..200] : ex.Message;
            }
            await db.SaveChangesAsync(ct);
        }
    }
}
