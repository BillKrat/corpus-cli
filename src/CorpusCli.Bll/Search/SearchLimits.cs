namespace CorpusCli.Bll.Search;

/// <summary>The hard bounds every search obeys, so no tool can return an unbounded result.</summary>
internal static class SearchLimits
{
    public const int MaxQueryLength = 1_000;

    public const int MaxScopeLength = 500;

    public const int MaxContextLines = 10;

    public const int MaxMatchesCeiling = 200;

    public const int MinCharacters = 1_000;

    public const int MaxCharactersCeiling = 100_000;

    public static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);
}
