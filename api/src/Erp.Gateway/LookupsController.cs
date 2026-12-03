using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Erp.Gateway;

// One call for the form dropdowns: merges each service's own lookups, passing the caller's token on.
[ApiController]
[Route("api/v1/lookups")]
[Authorize]
public class LookupsController(IHttpClientFactory http) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var auth = Request.Headers.Authorization.ToString();
        async Task<JsonObject> Get(string service)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/{service}/lookups");
            request.Headers.TryAddWithoutValidation("Authorization", auth);
            using var response = await http.CreateClient(service).SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<JsonObject>(cancellationToken: ct))!;
        }

        try
        {
            var parts = await Task.WhenAll(Get("hr"), Get("inventory"), Get("finance"));
            var merged = new JsonObject();
            foreach (var part in parts)
                foreach (var (key, value) in part.ToList())
                {
                    part.Remove(key);
                    merged[key] = value;
                }
            return Content(merged.ToJsonString(new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)), "application/json");
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, new { error = "a backing service is not reachable yet, retry in a moment" });
        }
    }
}
