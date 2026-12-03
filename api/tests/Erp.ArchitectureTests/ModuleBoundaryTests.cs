using System.Reflection;
using Xunit;

namespace Erp.ArchitectureTests;

// Module rule from ARCHITECTURE.md: entities of one module never reference
// another module's types. Composition across modules happens in controllers
// and application services, not in the domain model.
public class ModuleBoundaryTests
{
    private static readonly string[] Modules = { "Identity", "Hr", "Inventory", "Finance" };

    [Fact]
    public void Module_entities_do_not_reference_other_modules()
    {
        var assembly = typeof(Erp.Api.Modules.Identity.User).Assembly;
        var violations = new List<string>();
        foreach (var module in Modules)
        {
            var others = Modules.Where(m => m != module).Select(m => $"Erp.Api.Modules.{m}").ToArray();
            var entityTypes = assembly.GetTypes()
                .Where(t => t.Namespace == $"Erp.Api.Modules.{module}" && t.IsClass && !t.Name.EndsWith("Controller"));
            foreach (var type in entityTypes)
            {
                var dependencies = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Select(p => p.PropertyType)
                    .Concat(type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(f => f.FieldType))
                    .SelectMany(Flatten);
                foreach (var dep in dependencies)
                    foreach (var other in others)
                        if (dep.Namespace?.StartsWith(other) == true)
                            violations.Add($"{type.FullName} -> {dep.FullName}");
            }
        }
        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    private static IEnumerable<Type> Flatten(Type type)
    {
        yield return type;
        if (type.IsGenericType)
            foreach (var arg in type.GetGenericArguments())
                foreach (var flat in Flatten(arg))
                    yield return flat;
    }
}
