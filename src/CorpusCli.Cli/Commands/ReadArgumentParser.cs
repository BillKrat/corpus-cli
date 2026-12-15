using CorpusCli.Core.Messages;
using static CorpusCli.Cli.Commands.ArgumentReader;

namespace CorpusCli.Cli.Commands;

/// <summary>The outcome of reading <c>corpus read</c> arguments: a request, or a message for the user.</summary>
public sealed record ReadParseResult(ReadRequest? Request, string? Error);

/// <summary>Reads the arguments after <c>read</c>. Only range rules that protect the tool live in the Bll.</summary>
public static class ReadArgumentParser
{
    public static ReadParseResult Parse(IReadOnlyList<string> args)
    {
        var request = new ReadRequest(string.Empty);
        string? path = null;
        bool optionsEnded = false;

        for (int i = 0; i < args.Count; i++)
        {
            string arg = args[i];

            if (optionsEnded || !arg.StartsWith('-') || arg == "-")
            {
                if (path is not null)
                {
                    return Fail("Give the document path once; quote it if it has spaces.");
                }

                path = arg;
                continue;
            }

            switch (arg)
            {
                case "--":
                    optionsEnded = true;
                    break;
                case "--start" or "-n":
                    if (!TryNumber(args, ref i, out int start))
                    {
                        return Fail($"{arg} needs a whole number.");
                    }

                    request = request with { StartLine = start };
                    break;
                case "--lines" or "-l":
                    if (!TryNumber(args, ref i, out int lines))
                    {
                        return Fail($"{arg} needs a whole number.");
                    }

                    request = request with { LineCount = lines };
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

        return path is null
            ? Fail("Give the corpus-relative path of the document to read, as shown by a search.")
            : new ReadParseResult(request with { Path = path }, null);
    }

    private static ReadParseResult Fail(string message) => new(null, message);
}
