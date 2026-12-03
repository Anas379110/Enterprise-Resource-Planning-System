using Erp.Shared;
using Yarp.ReverseProxy.Configuration;

var builder = WebApplication.CreateBuilder(args);
builder.AddErpDefaults();

string Url(string key, string fallback)
{
    var value = (builder.Configuration[key] ?? fallback).TrimEnd('/');
    return value.StartsWith("http") ? value : "https://" + value;
}
var services = new Dictionary<string, string>
{
    ["identity"] = Url("IDENTITY_URL", "http://localhost:5081"),
    ["hr"] = Url("HR_URL", "http://localhost:5082"),
    ["inventory"] = Url("INVENTORY_URL", "http://localhost:5083"),
    ["finance"] = Url("FINANCE_URL", "http://localhost:5084"),
};
foreach (var (name, url) in services)
    builder.Services.AddHttpClient(name, client => { client.BaseAddress = new Uri(url); client.Timeout = TimeSpan.FromSeconds(90); });

// Public API paths stay exactly as the web app calls them; the gateway sends each prefix to its service.
// /internal is never routed, and /api/v1/lookups and /api/v1/reporting are answered by the gateway itself.
var routes = new[]
{
    Route("identity-auth", "/api/v1/auth/{**rest}", "identity"),
    Route("identity-users", "/api/v1/users/{**rest}", "identity"),
    Route("hr", "/api/v1/hr/{**rest}", "hr"),
    Route("inventory", "/api/v1/inventory/{**rest}", "inventory"),
    Route("finance", "/api/v1/finance/{**rest}", "finance"),
};
var clusters = services.Select(s => new ClusterConfig
{
    ClusterId = s.Key,
    Destinations = new Dictionary<string, DestinationConfig> { ["main"] = new() { Address = s.Value + "/" } }
}).ToArray();
builder.Services.AddReverseProxy().LoadFromMemory(routes, clusters);

var app = builder.Build();
app.UseErpDefaults("erp-gateway");
app.MapReverseProxy();
app.Run();

static RouteConfig Route(string id, string path, string cluster) => new()
{
    RouteId = id,
    ClusterId = cluster,
    Match = new RouteMatch { Path = path },
};

public partial class Program { }
