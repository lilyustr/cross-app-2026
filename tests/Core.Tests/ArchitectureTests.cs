using Core.Domain;

namespace Core.Tests;

public sealed class ArchitectureTests
{
    [Fact]
    public void Core_ShouldNotReference_InfrastructureOrWebAssemblies()
    {
        var coreAssembly = typeof(Product).Assembly;
        var referencedAssemblies = coreAssembly
            .GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToList();

        string[] forbiddenPrefixes =
        [
            "Microsoft.EntityFrameworkCore",
            "Microsoft.AspNetCore",
            "Microsoft.Data.Sqlite",
            "Infrastructure",
            "Api",
            "Web",
            "Cli"
        ];

        var violations = referencedAssemblies
            .Where(name => forbiddenPrefixes.Any(prefix =>
                name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        Assert.Empty(violations);
    }
}
