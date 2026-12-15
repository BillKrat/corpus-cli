using CorpusCli.Core.Entities;
using CorpusCli.Core.Messages;
using CorpusCli.Dal.FileSystem.Security;
using CorpusCli.Dal.FileSystem.Text;

namespace CorpusCli.Dal.FileSystem.Read;

/// <summary>
/// Reads a range of lines from one file with the same line splitting as the search scan, so a line number
/// cited by a search is the same line here. The whole file is read to count its lines; only the range is kept.
/// </summary>
internal static class DocumentReader
{
    private const int BufferSize = 64 * 1024;

    public static ReadResponse Read(string fullPath, string relativePath, ReadRequest request)
    {
        int last = (int)Math.Min((long)request.StartLine + request.LineCount - 1, int.MaxValue);
        var lines = new List<string>(Math.Min(request.LineCount, 128));
        int total = 0;

        using var reader = new StreamReader(fullPath, System.Text.Encoding.UTF8, detectEncodingFromByteOrderMarks: true, BufferSize);

        while (reader.ReadLine() is { } line)
        {
            total++;
            if (total >= request.StartLine && total <= last)
            {
                // A single line can be huge; never hold more of it than the caller could be given.
                lines.Add(LineExcerpt.Cut(line, 0, 0, request.MaxCharacters));
            }
        }

        var citation = new Citation(
            relativePath,
            CorpusSandbox.CollectionOf(relativePath),
            request.StartLine,
            request.StartLine + lines.Count - 1);

        return new ReadResponse(citation, lines, total, Truncated: false);
    }
}
