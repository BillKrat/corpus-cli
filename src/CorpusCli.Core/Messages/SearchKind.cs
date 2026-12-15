namespace CorpusCli.Core.Messages;

/// <summary>How the query text of a search is read.</summary>
public enum SearchKind
{
    /// <summary>The query is plain text; every character is literal.</summary>
    Literal,

    /// <summary>The query is a regular expression applied to one line at a time.</summary>
    Regex,
}
