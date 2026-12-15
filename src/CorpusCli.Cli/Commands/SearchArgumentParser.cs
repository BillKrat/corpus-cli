using System.Globalization;
using CorpusCli.Core.Messages;

namespace CorpusCli.Cli.Commands;

/// <summary>The outcome of reading <c>corpus search</c> arguments: a request, or a message for the user.</summary>
public sealed record SearchParseResult(SearchRequest? Request, string? Error);

/// <summary>
/// Reads the arguments after <c>search</c>. Hand-written for now because the command surface is still an open decision
/// (see AGENTS.md); only range rules that protect the tool live in the Bll.
/// </summary>
public static class SearchArgumentParser
{
    public static SearchParseResult Parse(IReadOnlyList<string> args)
    {
        var request = new SearchRequest(string.Empty);
        string? query = null;
        bool optionsEnded = false;

        for (int i = 0; i < args.Count; i++)
        {
            string arg = args[i];

            if (optionsEnded || !arg.StartsWith('-') || arg == "-")
            {
                if (query is not null)
                {
                    return Fail("Give the query once; quote it if it has spaces.");
                }

                query = arg;
                continue;
            }

            switch (arg)
            {
                case "--":
                    optionsEnded = true;
                    break;
                case "--regex":
                    request = request with { Kind = SearchKind.Regex };
                    break;
                case "--exact":
                    request = request with { Folding = TextFolding.None };
                    break;
                case "--scope" or "-s":
                    if (!TryValue(args, ref i, out string? scope))
                    {
                        return Fail($"{arg} needs a value.");
                    }

                    request = request with { Scope = scope };
                    break;
                case "--context" or "-C":
                    if (!TryNumber(args, ref i, out int context))
                    {
                        return Fail($"{arg} needs a whole number.");
                    }

                    request = request with { ContextLines = context };
                    break;
                case "--max" or "-m":
                    if (!TryNumber(args, ref i, out int max))
                    {
                        return Fail($"{arg} needs a whole number.");
                    }

                    request = request with { MaxMatches = max };
                    break;
                case "--max-chars":
                    if (!TryNumber(args, ref i, out int maxChars))
                    {
                        return Fail($"{arg} needs a whole number.");
                    }

                    request = request with { MaxCharacters = maxChars };
                    break;
                default:
                    return Fail($"Unknown option {arg}. Run \"corpus help\".");
            }
        }

        return query is null
            ? Fail("Give the text or pattern to find.")
            : new SearchParseResult(request with { Query = query }, null);
    }

    private static SearchParseResult Fail(string message) => new(null, message);

    private static bool TryValue(IReadOnlyList<string> args, ref int i, out string? value)
    {
        value = i + 1 < args.Count ? args[++i] : null;

        return value is not null;
    }

    private static bool TryNumber(IReadOnlyList<string> args, ref int i, out int number)
    {
        number = 0;

        return TryValue(args, ref i, out string? text)
            && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);
    }
}
