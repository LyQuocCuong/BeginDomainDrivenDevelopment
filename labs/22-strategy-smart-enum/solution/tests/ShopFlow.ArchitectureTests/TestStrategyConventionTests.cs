using System.Text.RegularExpressions;

namespace ShopFlow.ArchitectureTests;

/// <summary>
/// Lab 20: rules about the TESTS themselves. The EF Core in-memory provider is "highly discouraged" as a database
/// fake (no transactions, no SQL, no constraints, different query semantics): tests pass, production fails.
/// ShopFlow fakes at the PORT (hand-written in-memory repositories) and tests the adapters against real PostgreSQL.
/// </summary>
public class TestStrategyConventionTests
{
    private static DirectoryInfo SolutionRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !dir.EnumerateFiles("*.slnx").Any()) dir = dir.Parent;
        return dir ?? throw new InvalidOperationException("ShopFlow.slnx not found above " + AppContext.BaseDirectory);
    }

    [Fact]
    public void No_project_uses_the_EF_Core_in_memory_provider()
    {
        var offenders = SolutionRoot().EnumerateFiles("*.csproj", SearchOption.AllDirectories)
            .Where(f => File.ReadAllText(f.FullName).Contains("Microsoft.EntityFrameworkCore.InMemory"))
            .Select(f => f.Name)
            .ToList();

        offenders.ShouldBeEmpty();
    }

    [Fact]
    public void Every_test_project_that_needs_Docker_is_marked_as_integration()
    {
        // The fast loop (dotnet test -- --filter-not-trait "Category=Integration") must not start containers.
        var root = SolutionRoot();
        var usesContainers = root.EnumerateFiles("*.cs", SearchOption.AllDirectories)
            .Where(f => !f.FullName.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .Where(f => Regex.IsMatch(File.ReadAllText(f.FullName), @"^\[Collection\(Postgres", RegexOptions.Multiline))
            .Where(f => !File.ReadAllText(f.FullName).Contains("Trait(\"Category\", \"Integration\")"))
            .Where(f => !File.Exists(Path.Combine(f.DirectoryName!, "AssemblyInfo.cs"))
                        || !File.ReadAllText(Path.Combine(f.DirectoryName!, "AssemblyInfo.cs")).Contains("assembly: Trait(\"Category\", \"Integration\")"))
            .Select(f => f.Name)
            .ToList();

        usesContainers.ShouldBeEmpty();
    }
}
