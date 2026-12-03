using System.Reflection;
using Xunit;

namespace Erp.ArchitectureTests;

// Service rule from ARCHITECTURE.md: a service may reference Erp.Shared and nothing else of ours.
// Services talk to each other over HTTP, never through code.
public class ServiceBoundaryTests
{
    private static readonly Assembly[] Services =
    {
        typeof(Erp.Identity.User).Assembly,
        typeof(Erp.Hr.Employee).Assembly,
        typeof(Erp.Inventory.Product).Assembly,
        typeof(Erp.Finance.Invoice).Assembly,
    };

    [Fact]
    public void Services_reference_only_the_shared_library()
    {
        var violations = new List<string>();
        foreach (var service in Services)
            foreach (var reference in service.GetReferencedAssemblies())
                if (reference.Name!.StartsWith("Erp.") && reference.Name != "Erp.Shared")
                    violations.Add($"{service.GetName().Name} -> {reference.Name}");
        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void Each_service_owns_its_own_schema()
    {
        var expected = new Dictionary<string, string>
        {
            ["Erp.Identity"] = "identity", ["Erp.Hr"] = "hr", ["Erp.Inventory"] = "inventory", ["Erp.Finance"] = "finance",
        };
        foreach (var service in Services)
        {
            var context = service.GetTypes().Single(t => typeof(Microsoft.EntityFrameworkCore.DbContext).IsAssignableFrom(t));
            var options = new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder()
                .UseNpgsql("Host=x;Database=x").Options;
            var ctorOptions = typeof(Microsoft.EntityFrameworkCore.DbContextOptions<>).MakeGenericType(context);
            var typed = Activator.CreateInstance(ctorOptions, options.Extensions.ToDictionary(e => e.GetType(), e => (object)e)) ;
            using var db = (Microsoft.EntityFrameworkCore.DbContext)Activator.CreateInstance(context, typed)!;
            var schemas = db.Model.GetEntityTypes().Select(e => e.GetSchema()).Distinct().ToList();
            Assert.Equal(new[] { expected[service.GetName().Name!] }, schemas);
        }
    }
}
