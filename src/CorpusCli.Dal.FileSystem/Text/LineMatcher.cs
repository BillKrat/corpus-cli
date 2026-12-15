using System.Text.RegularExpressions;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;

namespace CorpusCli.Dal.FileSystem.Text;

/// <summary>Decides whether one line matches and where. Built once per search and shared by all reader threads.</summary>
internal abstract class LineMatcher
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

    /// <summary>True when the line matches; <paramref name="index"/> and <paramref name="length"/> locate it in the original line.</summary>
    public abstract bool TryMatch(string line, out int index, out int length);

    public static LineMatcher Create(SearchRequest request)
    {
        if (request.Kind == SearchKind.Regex)
        {
            return new RegexLineMatcher(request.Query, request.Folding != TextFolding.None);
        }

        return request.Folding == TextFolding.None
            ? new ExactLineMatcher(request.Query)
            : new FoldedLineMatcher(request.Query);
    }

    private sealed class ExactLineMatcher(string query) : LineMatcher
    {
        public override bool TryMatch(string line, out int index, out int length)
        {
            index = line.IndexOf(query, StringComparison.Ordinal);
            length = query.Length;

            return index >= 0;
        }
    }

    private sealed class FoldedLineMatcher : LineMatcher
    {
        private readonly string _folded;
        private readonly bool _queryIsAscii;

        public FoldedLineMatcher(string query)
        {
            _folded = TextFolder.Fold(query);
            if (_folded.Length == 0)
            {
                throw new InvalidRequestException("The query has no searchable characters once accents are ignored.");
            }

            _queryIsAscii = System.Text.Ascii.IsValid(_folded);
        }

        public override bool TryMatch(string line, out int index, out int length)
        {
            index = -1;
            length = 0;

            // Plain ASCII lines are the common case and need no folding; they cannot match a query with accents left in it.
            if (System.Text.Ascii.IsValid(line))
            {
                if (!_queryIsAscii)
                {
                    return false;
                }

                index = line.IndexOf(_folded, StringComparison.OrdinalIgnoreCase);
                length = _folded.Length;

                return index >= 0;
            }

            string foldedLine = TextFolder.Fold(line, buildMap: true, out int[]? map);
            int at = foldedLine.IndexOf(_folded, StringComparison.Ordinal);
            if (at < 0)
            {
                return false;
            }

            if (map is null)
            {
                index = at;
                length = _folded.Length;

                return true;
            }

            index = map[at];
            int last = map[at + _folded.Length - 1];
            length = last - index + 1;

            return true;
        }
    }

    private sealed class RegexLineMatcher : LineMatcher
    {
        private readonly Regex _regex;

        public RegexLineMatcher(string pattern, bool ignoreCase)
        {
            RegexOptions options = RegexOptions.CultureInvariant | (ignoreCase ? RegexOptions.IgnoreCase : RegexOptions.None);

            try
            {
                _regex = new Regex(pattern, options, RegexTimeout);
            }
            catch (ArgumentException ex)
            {
                throw new InvalidRequestException($"The pattern is not a valid regular expression: {ex.Message}");
            }
        }

        public override bool TryMatch(string line, out int index, out int length)
        {
            try
            {
                Match match = _regex.Match(line);
                index = match.Success ? match.Index : -1;
                length = match.Success ? match.Length : 0;

                return match.Success;
            }
            catch (RegexMatchTimeoutException)
            {
                throw new InvalidRequestException("The pattern took too long to run on a line. Simplify it or use a literal search.");
            }
        }
    }
}
