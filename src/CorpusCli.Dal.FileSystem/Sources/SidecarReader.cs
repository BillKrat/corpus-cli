using System.Text.Json;
using CorpusCli.Core.Entities;
using CorpusCli.Dal.FileSystem.Security;

namespace CorpusCli.Dal.FileSystem.Sources;

/// <summary>
/// Finds and reads the provenance sidecar for a document: a per-work <c>name.source.json</c> next to it, otherwise the
/// nearest <c>_source.json</c> in its folder or a parent folder, up to the corpus root. A sidecar that is missing,
/// too large or not valid JSON is skipped, never trusted and never guessed at.
/// </summary>
internal static class SidecarReader
{
    public const string FolderSidecarName = "_source.json";

    private const string WorkSidecarSuffix = ".source.json";
    private const long MaxSidecarBytes = 256 * 1024;

    public static Provenance? Find(string root, string documentFullPath)
    {
        string? folder = Path.GetDirectoryName(documentFullPath);
        string name = Path.GetFileName(documentFullPath);
        string stem = Path.GetFileNameWithoutExtension(documentFullPath);

        if (folder is null)
        {
            return null;
        }

        foreach (string candidate in new[] { stem + WorkSidecarSuffix, name + WorkSidecarSuffix })
        {
            if (TryRead(root, Path.Combine(folder, candidate)) is { } found)
            {
                return found;
            }
        }

        for (string? current = folder; current is not null && IsInside(root, current); current = Path.GetDirectoryName(current))
        {
            if (TryRead(root, Path.Combine(current, FolderSidecarName)) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    private static bool IsInside(string root, string folder) =>
        string.Equals(folder, root, StringComparison.Ordinal)
        || folder.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal);

    private static Provenance? TryRead(string root, string sidecar)
    {
        try
        {
            var info = new FileInfo(sidecar);
            if (!info.Exists || info.Length > MaxSidecarBytes || info.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                return null;
            }

            using JsonDocument json = JsonDocument.Parse(File.ReadAllBytes(sidecar));
            JsonElement top = json.RootElement;
            if (top.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            return new Provenance(
                Text(top, "source_name"),
                Text(top, "source_url"),
                Text(top, "license"),
                Text(top, "license_details"),
                Flag(top, "attribution_required"),
                Text(top, "attribution_text"),
                Text(top, "language"),
                Text(top, "date_downloaded"),
                CorpusSandbox.ToRelative(root, sidecar));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static bool? Flag(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? value.GetBoolean()
            : null;
}
