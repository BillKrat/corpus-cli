using CorpusCli.Core.Messages;
using static CorpusCli.Cli.Commands.ArgumentReader;

namespace CorpusCli.Cli.Commands;

/// <summary>The outcome of reading <c>corpus list</c> arguments: a request, or a message for the user.</summary>
public sealed record ListParseResult(ListRequest? Request, string? Error);

/// <summary>Reads the arguments after <c>list</c>: an optional folder path and the entry limit.</summary>
public static class ListArgumentParser
{
    public static ListParseResult Parse(IReadOnlyList<string> args)
    {
        var request = new ListRequest();
        string? path = null;
        bool optionsEnded = false;

        for (int i = 0; i < args.Count; i++)
        {
            string arg = args[i];

            if (optionsEnded || !arg.StartsWith('-') || arg == "-")
            {
                if (path is not null)
                {
                    return Fail("Give the folder path once; quote it if it has spaces.");
                }

                path = arg;
                continue;
            }

            switch (arg)
            {
                case "--":
                    optionsEnded = true;
                    break;
                case "--max" or "-m":
                    if (!TryNumber(args, ref i, out int max))
                    {
                        return Fail($"{arg} needs a whole number.");
                    }

                    request = request with { MaxEntries = max };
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

        return new ListParseResult(request with { Path = path }, null);
    }

    private static ListParseResult Fail(string message) => new(null, message);
}
