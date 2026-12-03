using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Erp.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;

namespace Erp.Gateway;

// The dashboard combines one summary from each service. The combined answer is cached
// (Redis when configured) so repeat requests do not fan out to three services.
[ApiController]
[Route("api/v1/reporting")]
[Authorize]
public class ReportingController(IHttpClientFactory http, IConfiguration config, IDistributedCache cache) : ControllerBase
{
    private static readonly DistributedCacheEntryOptions CacheLifetime =
        new() { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60) };

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var cached = await cache.GetStringAsync(CacheKeys.Dashboard, ct);
        if (cached is not null) return Content(cached, "application/json");

        var token = ErpDefaults.CreateServiceToken(config, "erp-gateway");
        async Task<JsonNode> Get(string service)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/internal/summary");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            using var response = await http.CreateClient(service).SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<JsonNode>(cancellationToken: ct))!;
        }

        JsonNode hr, inventory, finance;
        try
        {
            var all = await Task.WhenAll(Get("hr"), Get("inventory"), Get("finance"));
            (hr, inventory, finance) = (all[0], all[1], all[2]);
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, new { error = "a backing service is not reachable yet, retry in a moment" });
        }

        var payload = new JsonObject
        {
            ["headcount"] = hr["headcount"]!.DeepClone(),
            ["pendingLeave"] = hr["pendingLeave"]!.DeepClone(),
            ["lowStock"] = inventory["lowStock"]!.DeepClone(),
            ["revenue"] = finance["revenue"]!.DeepClone(),
            ["receivables"] = finance["receivables"]!.DeepClone(),
            ["recentMovements"] = inventory["recentMovements"]!.DeepClone(),
        }.ToJsonString(new JsonSerializerOptions(JsonSerializerDefaults.Web));
        await cache.SetStringAsync(CacheKeys.Dashboard, payload, CacheLifetime, ct);
        return Content(payload, "application/json");
    }
}
