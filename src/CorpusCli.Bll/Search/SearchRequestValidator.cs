using System.Text.RegularExpressions;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;

namespace CorpusCli.Bll.Search;

/// <summary>Business rules for a search request. Every failure is an <see cref="InvalidRequestException"/> with a plain message.</summary>
internal static class SearchRequestValidator
{
    public static void Validate(SearchRequest request)
    {
        ValidateQuery(request);
        ValidateScope(request.Scope);

        Range(request.ContextLines, 0, SearchLimits.MaxContextLines, "ContextLines");
        Range(request.MaxMatches, 1, SearchLimits.MaxMatchesCeiling, "MaxMatches");
        Range(request.MaxCharacters, SearchLimits.MinCharacters, SearchLimits.MaxCharactersCeiling, "MaxCharacters");
    }

    private static void ValidateQuery(SearchRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Query))
        {
            throw new InvalidRequestException("The query is empty. Give some text or a pattern to find.");
        }

        if (request.Query.Length > SearchLimits.MaxQueryLength)
        {
            throw new InvalidRequestException($"The query is too long (the limit is {SearchLimits.MaxQueryLength} characters).");
        }

        if (request.Kind != SearchKind.Regex)
        {
            return;
        }

        try
        {
            _ = new Regex(request.Query, RegexOptions.CultureInvariant, SearchLimits.RegexTimeout);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidRequestException($"The pattern is not a valid regular expression: {ex.Message}");
        }
    }

    private static void ValidateScope(string? scope)
    {
        if (scope is null)
        {
            return;
        }

        if (scope.Length == 0 || scope.Length > SearchLimits.MaxScopeLength)
        {
            throw new InvalidRequestException($"The scope must be 1 to {SearchLimits.MaxScopeLength} characters, or left out to search everything.");
        }

        bool bad = scope.Any(char.IsControl)
            || scope.StartsWith('/') || scope.StartsWith('\\')
            || scope.Contains(':')
            || scope.Split('/', '\\').Any(segment => segment == "..");

        if (bad)
        {
            throw new InvalidRequestException("The scope must be a path inside the corpus, such as \"05_ccel\" (no \"..\", drive letters or leading slash).");
        }
    }

    private static void Range(int value, int min, int max, string name)
    {
        if (value < min || value > max)
        {
            throw new InvalidRequestException($"{name} must be between {min} and {max}.");
        }
    }
}
