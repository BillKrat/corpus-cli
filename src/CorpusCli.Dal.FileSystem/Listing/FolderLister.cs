using CorpusCli.Core.Entities;
using CorpusCli.Core.Messages;
using CorpusCli.Dal.FileSystem.Security;

namespace CorpusCli.Dal.FileSystem.Listing;

/// <summary>Lists the folders and corpus documents directly inside one folder. Hidden, system and linked entries are left out.</summary>
internal static class FolderLister
{
    private static readonly EnumerationOptions Rules = new()
    {
        RecurseSubdirectories = false,
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint,
    };

    public static ListResponse List(string root, string folder, ListRequest request, IEnumerable<string> extensions)
    {
        var entries = new List<CorpusEntry>();

        foreach (FileSystemInfo info in new DirectoryInfo(folder).EnumerateFileSystemInfos("*", Rules))
        {
            string relative = CorpusSandbox.ToRelative(root, info.FullName);

            if (info is DirectoryInfo)
            {
                entries.Add(new CorpusEntry(relative, info.Name, IsFolder: true, SizeBytes: null));
            }
            else if (info is FileInfo file && extensions.Contains(file.Extension, StringComparer.OrdinalIgnoreCase))
            {
                entries.Add(new CorpusEntry(relative, info.Name, IsFolder: false, file.Length));
            }
        }

        CorpusEntry[] ordered = entries
            .OrderByDescending(e => e.IsFolder)
            .ThenBy(e => e.Name, StringComparer.Ordinal)
            .ToArray();

        CorpusEntry[] shown = ordered.Length > request.MaxEntries ? ordered[..request.MaxEntries] : ordered;
        string listed = string.Equals(folder, root, StringComparison.Ordinal) ? string.Empty : CorpusSandbox.ToRelative(root, folder);

        return new ListResponse(listed, shown, ordered.Length, Truncated: shown.Length < ordered.Length);
    }
}
