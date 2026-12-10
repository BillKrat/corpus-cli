using System.Xml.Linq;

namespace CorpusCli.Architecture.Tests.Support;

/// <summary>A project file read from disk: its project and package references.</summary>
internal sealed record ProjectNode(
    string Name,
    string Directory,
    IReadOnlySet<string> ProjectReferences,
    IReadOnlySet<string> PackageReferences);

/// <summary>The repository's projects, read from the .csproj files so the rules see what the build sees.</summary>
internal sealed class ProjectGraph
{
    private static readonly Lazy<ProjectGraph> LazyCurrent = new(Load);

    public static ProjectGraph Current => LazyCurrent.Value;

    public string RepositoryRoot { get; }

    public IReadOnlyDictionary<string, ProjectNode> Projects { get; }

    public IEnumerable<ProjectNode> Sources => Projects.Values.Where(p => IsUnder(p, "src"));

    public IEnumerable<ProjectNode> Tests => Projects.Values.Where(p => IsUnder(p, "tests"));

    private ProjectGraph(string root, IReadOnlyDictionary<string, ProjectNode> projects)
    {
        RepositoryRoot = root;
        Projects = projects;
    }

    private bool IsUnder(ProjectNode project, string folder) =>
        Path.GetRelativePath(RepositoryRoot, project.Directory)
            .StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.Ordinal);

    private static ProjectGraph Load()
    {
        string root = FindRoot();
        var projects = new Dictionary<string, ProjectNode>(StringComparer.Ordinal);

        foreach (string folder in new[] { "src", "tests" })
        {
            string path = Path.Combine(root, folder);
            if (!System.IO.Directory.Exists(path))
            {
                continue;
            }

            foreach (string file in System.IO.Directory.EnumerateFiles(path, "*.csproj", SearchOption.AllDirectories))
            {
                ProjectNode node = Read(file);
                projects[node.Name] = node;
            }
        }

        return new ProjectGraph(root, projects);
    }

    private static ProjectNode Read(string file)
    {
        XElement project = XDocument.Load(file).Root!;

        HashSet<string> projectRefs = project.Descendants("ProjectReference")
            .Select(e => Path.GetFileNameWithoutExtension(((string)e.Attribute("Include")!).Replace('\\', '/')))
            .ToHashSet(StringComparer.Ordinal);

        HashSet<string> packageRefs = project.Descendants("PackageReference")
            .Select(e => (string)e.Attribute("Include")!)
            .ToHashSet(StringComparer.Ordinal);

        return new ProjectNode(
            Path.GetFileNameWithoutExtension(file),
            Path.GetDirectoryName(file)!,
            projectRefs,
            packageRefs);
    }

    private static string FindRoot()
    {
        string? current = AppContext.BaseDirectory;
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current, "CorpusCli.slnx")))
            {
                return current;
            }

            current = Path.GetDirectoryName(current);
        }

        throw new InvalidOperationException("CorpusCli.slnx was not found above " + AppContext.BaseDirectory);
    }
}
