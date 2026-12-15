namespace CorpusCli.Dal.FileSystem.Text;

/// <summary>Cuts an over-long line down to a window around the match so results stay bounded.</summary>
internal static class LineExcerpt
{
    private const string Ellipsis = "…";

    public static string Cut(string line, int matchIndex, int matchLength, int maxCharacters)
    {
        if (line.Length <= maxCharacters)
        {
            return line;
        }

        int spare = Math.Max(0, maxCharacters - matchLength);
        int start = Math.Clamp(matchIndex - (spare / 2), 0, line.Length - maxCharacters);
        string window = line.Substring(start, maxCharacters);

        return (start > 0 ? Ellipsis : string.Empty) + window + (start + maxCharacters < line.Length ? Ellipsis : string.Empty);
    }
}
