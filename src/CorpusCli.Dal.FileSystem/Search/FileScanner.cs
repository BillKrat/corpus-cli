using CorpusCli.Core.Entities;
using CorpusCli.Dal.FileSystem.Text;

namespace CorpusCli.Dal.FileSystem.Search;

/// <summary>What one file contributed to a search.</summary>
internal sealed record FileScanResult(string RelativePath, int MatchCount, IReadOnlyList<SearchHit> Hits);

/// <summary>Reads one file line by line, counting every match and keeping the first few with their context.</summary>
internal static class FileScanner
{
    private const int BufferSize = 64 * 1024;

    public static FileScanResult Scan(
        string fullPath,
        string relativePath,
        LineMatcher matcher,
        int contextLines,
        int maxHits,
        int maxLineCharacters)
    {
        string collection = CollectionOf(relativePath);
        var hits = new List<HitBuilder>();
        var pending = new List<HitBuilder>();
        var before = new Queue<string>(contextLines);
        int matchCount = 0;
        int lineNumber = 0;

        using var reader = new StreamReader(fullPath, System.Text.Encoding.UTF8, detectEncodingFromByteOrderMarks: true, BufferSize);

        while (reader.ReadLine() is { } line)
        {
            lineNumber++;

            for (int p = pending.Count - 1; p >= 0; p--)
            {
                pending[p].After.Add(LineExcerpt.Cut(line, 0, 0, maxLineCharacters));
                if (pending[p].After.Count >= contextLines)
                {
                    pending.RemoveAt(p);
                }
            }

            if (matcher.TryMatch(line, out int index, out int length))
            {
                matchCount++;

                if (hits.Count < maxHits)
                {
                    var hit = new HitBuilder(lineNumber, LineExcerpt.Cut(line, index, length, maxLineCharacters), [.. before]);
                    hits.Add(hit);
                    if (contextLines > 0)
                    {
                        pending.Add(hit);
                    }
                }
            }

            if (contextLines > 0)
            {
                if (before.Count == contextLines)
                {
                    before.Dequeue();
                }

                before.Enqueue(LineExcerpt.Cut(line, 0, 0, maxLineCharacters));
            }
        }

        return new FileScanResult(
            relativePath,
            matchCount,
            hits.ConvertAll(h => h.Build(relativePath, collection)));
    }

    private static string CollectionOf(string relativePath)
    {
        int slash = relativePath.IndexOf('/');

        return slash < 0 ? string.Empty : relativePath[..slash];
    }

    private sealed class HitBuilder(int matchLine, string line, List<string> before)
    {
        public List<string> After { get; } = [];

        public SearchHit Build(string path, string collection) =>
            new(
                new Citation(path, collection, matchLine - before.Count, matchLine + After.Count),
                matchLine,
                line,
                before,
                After);
    }
}
