using CorpusCli.Core.Exceptions;
using CorpusCli.Dal.FileSystem.Options;

namespace CorpusCli.Dal.FileSystem.Security;

/// <summary>
/// Keeps every path the tool reads inside the corpus folder. Scopes with "..", rooted scopes and any
/// folder or file reached through a symbolic link are rejected, so a request cannot escape the root.
/// </summary>
internal sealed class CorpusSandbox
{
    private readonly FileSystemCorpusOptions _options;

    public CorpusSandbox(FileSystemCorpusOptions options)
    {
        _options = options;
    }

    /// <summary>The full path of the corpus folder, without a trailing separator.</summary>
    public string Root
    {
        get
        {
            if (string.IsNullOrWhiteSpace(_options.RootPath) || !Directory.Exists(_options.RootPath))
            {
                throw new CorpusUnavailableException(
                    "The folder of texts is not set or cannot be found. If you installed the extension, open its settings and " +
                    "choose the folder with Browse, or type the full path: a path that starts with ~ is not understood. " +
                    "On the command line, set CORPUS_ROOT to the folder that holds the corpus text.");
            }

            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(_options.RootPath));
        }
    }

    /// <summary>Resolves a corpus-relative scope to a full path and says whether it is a single file.</summary>
    public (string FullPath, bool IsFile) ResolveScope(string root, string? scope)
    {
        if (string.IsNullOrEmpty(scope))
        {
            return (root, false);
        }

        string[] segments = scope.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0 || segments.Any(s => s == ".." || s == "."))
        {
            throw new CorpusNotFoundException($"Scope not found in the corpus: {scope}");
        }

        string current = root;
        foreach (string segment in segments)
        {
            current = Path.Combine(current, segment);

            FileAttributes attributes;
            try
            {
                attributes = File.GetAttributes(current);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                throw new CorpusNotFoundException($"Scope not found in the corpus: {scope}");
            }

            if ((attributes & FileAttributes.ReparsePoint) != 0)
            {
                throw new CorpusNotFoundException($"Scope not found in the corpus: {scope}");
            }
        }

        bool isFile = (File.GetAttributes(current) & FileAttributes.Directory) == 0;

        return (current, isFile);
    }

    /// <summary>The first folder of a corpus-relative path (for example "05_ccel"); empty for a file at the root.</summary>
    public static string CollectionOf(string relativePath)
    {
        int slash = relativePath.IndexOf('/');

        return slash < 0 ? string.Empty : relativePath[..slash];
    }

    /// <summary>The corpus-relative path with "/" separators, as cited to the user.</summary>
    public static string ToRelative(string root, string fullPath) =>
        Path.GetRelativePath(root, fullPath).Replace(Path.DirectorySeparatorChar, '/');
}
