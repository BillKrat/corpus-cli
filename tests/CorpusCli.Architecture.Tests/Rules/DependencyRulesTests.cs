using CorpusCli.Architecture.Tests.Support;

namespace CorpusCli.Architecture.Tests.Rules;

/// <summary>
/// Layering rules from AGENTS.md (R1 to R3, R10). Presentation -> Business -> Data; only a Bll knows a Dal.
/// The allow-list is strict: a new project reference fails until the rule and AGENTS.md are changed on purpose.
/// </summary>
public class DependencyRulesTests
{
    private static readonly string[] AllowedEdges =
    [
        "CorpusCli.Bll -> CorpusCli.Core",
        "CorpusCli.Dal.FileSystem -> CorpusCli.Core",
        "CorpusCli.Presenters -> CorpusCli.Core",
        "CorpusCli.Cli -> CorpusCli.Core",
        "CorpusCli.Cli -> CorpusCli.Presenters",
        "CorpusCli.Mcp -> CorpusCli.Core",
        "CorpusCli.Mcp -> CorpusCli.Presenters",
        "CorpusCli.Host -> CorpusCli.Core",
        "CorpusCli.Host -> CorpusCli.Bll",
        "CorpusCli.Host -> CorpusCli.Dal.FileSystem",
        "CorpusCli.Host -> CorpusCli.Presenters",
        "CorpusCli.Host -> CorpusCli.Cli",
        "CorpusCli.Host -> CorpusCli.Mcp",
    ];

    private static readonly string[] PresentationProjects =
        ["CorpusCli.Presenters", "CorpusCli.Cli", "CorpusCli.Mcp"];

    private static readonly string[] DataProjectPrefixes = ["CorpusCli.Dal."];

    private static ProjectGraph Graph => ProjectGraph.Current;

    private static bool IsData(string project) =>
        DataProjectPrefixes.Any(prefix => project.StartsWith(prefix, StringComparison.Ordinal));

    [Fact]
    public void Source_project_references_match_the_allowed_graph()
    {
        string[] actual = Graph.Sources
            .SelectMany(p => p.ProjectReferences.Select(r => $"{p.Name} -> {r}"))
            .Order(StringComparer.Ordinal)
            .ToArray();

        string[] expected = AllowedEdges.Order(StringComparer.Ordinal).ToArray();

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Core_references_no_project_and_no_package()
    {
        ProjectNode core = Graph.Projects["CorpusCli.Core"];

        Assert.Empty(core.ProjectReferences);
        Assert.Empty(core.PackageReferences);
    }

    [Fact]
    public void Only_the_composition_root_references_a_data_project()
    {
        // The Bll reaches a Dal only through contracts in Core, so nobody but the host names a Dal project.
        string[] violations = Graph.Sources
            .Where(p => p.Name != "CorpusCli.Host")
            .SelectMany(p => p.ProjectReferences.Select(r => (From: p.Name, To: r)))
            .Where(e => IsData(e.To))
            .Select(e => $"{e.From} -> {e.To}")
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void Presentation_projects_reference_neither_the_business_layer_nor_a_data_project()
    {
        string[] violations = PresentationProjects
            .SelectMany(name => Graph.Projects[name].ProjectReferences.Select(r => (From: name, To: r)))
            .Where(e => e.To == "CorpusCli.Bll" || IsData(e.To))
            .Select(e => $"{e.From} -> {e.To}")
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void Business_and_data_projects_reference_only_Core()
    {
        string[] violations = new[] { "CorpusCli.Bll", "CorpusCli.Dal.FileSystem" }
            .SelectMany(name => Graph.Projects[name].ProjectReferences.Select(r => (From: name, To: r)))
            .Where(e => e.To != "CorpusCli.Core")
            .Select(e => $"{e.From} -> {e.To}")
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void Source_projects_never_reference_test_projects()
    {
        string[] violations = Graph.Sources
            .SelectMany(p => p.ProjectReferences.Select(r => (From: p.Name, To: r)))
            .Where(e => Graph.Tests.Any(t => t.Name == e.To))
            .Select(e => $"{e.From} -> {e.To}")
            .ToArray();

        Assert.Empty(violations);
    }
}
