using CorpusCli.Architecture.Tests.Support;

namespace CorpusCli.Architecture.Tests.Rules;

/// <summary>Layout rules from AGENTS.md (R11): nothing at a project root, every project in the solution.</summary>
public class LayoutRulesTests
{
    private static ProjectGraph Graph => ProjectGraph.Current;

    [Fact]
    public void Source_files_sit_in_folders_not_at_a_project_root()
    {
        // Program.cs is the one entry point the toolchain expects beside the project file.
        string[] violations = Graph.Sources
            .SelectMany(p => Directory.EnumerateFiles(p.Directory, "*.cs", SearchOption.TopDirectoryOnly))
            .Where(f => !(Path.GetFileName(f) == "Program.cs"
                && Path.GetFileName(Path.GetDirectoryName(f)) == "CorpusCli.Host"))
            .Select(f => Path.GetRelativePath(Graph.RepositoryRoot, f))
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void Every_project_is_part_of_the_solution()
    {
        string solution = File.ReadAllText(Path.Combine(Graph.RepositoryRoot, "CorpusCli.slnx"));

        string[] missing = Graph.Projects.Values
            .Where(p => !solution.Contains(p.Name + ".csproj", StringComparison.Ordinal))
            .Select(p => p.Name)
            .ToArray();

        Assert.Empty(missing);
    }

    [Fact]
    public void Project_names_follow_the_CorpusCli_prefix()
    {
        string[] violations = Graph.Projects.Keys
            .Where(name => !name.StartsWith("CorpusCli.", StringComparison.Ordinal))
            .ToArray();

        Assert.Empty(violations);
    }
}
