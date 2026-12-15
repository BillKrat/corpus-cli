using CorpusCli.Core.Messages;

namespace CorpusCli.Cli.Commands;

/// <summary>The outcome of reading <c>corpus provenance</c> arguments: a request, or a message for the user.</summary>
public sealed record ProvenanceParseResult(ProvenanceRequest? Request, string? Error);

/// <summary>Reads the arguments after <c>provenance</c>: one document path.</summary>
public static class ProvenanceArgumentParser
{
    public static ProvenanceParseResult Parse(IReadOnlyList<string> args)
    {
        string? path = null;
        bool optionsEnded = false;

        foreach (string arg in args)
        {
            if (!optionsEnded && arg == "--")
            {
                optionsEnded = true;
            }
            else if (!optionsEnded && arg.StartsWith('-') && arg != "-")
            {
                return Fail($"Unknown option {arg}. Run \"corpus help\".");
            }
            else if (path is not null)
            {
                return Fail("Give the document path once; quote it if it has spaces.");
            }
            else
            {
                path = arg;
            }
        }

        return path is null
            ? Fail("Give the corpus-relative path of the document, as shown by a search.")
            : new ProvenanceParseResult(new ProvenanceRequest(path), null);
    }

    private static ProvenanceParseResult Fail(string message) => new(null, message);
}
