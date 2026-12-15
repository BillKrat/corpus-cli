using CorpusCli.Core.Exceptions;

namespace CorpusCli.Bll.Validation;

/// <summary>Rules shared by every request: what a corpus path may look like and how far a number may go.</summary>
internal static class RequestRules
{
    public const int MaxPathLength = 500;

    public static void ValidatePath(string path, string name, string example)
    {
        if (path.Length == 0 || path.Length > MaxPathLength)
        {
            throw new InvalidRequestException($"The {name} must be 1 to {MaxPathLength} characters.");
        }

        if (EscapesCorpus(path))
        {
            throw new InvalidRequestException($"The {name} must be inside the corpus, such as \"{example}\" (no \"..\", drive letters or leading slash).");
        }
    }

    public static bool EscapesCorpus(string path) =>
        path.Any(char.IsControl)
        || path.StartsWith('/') || path.StartsWith('\\')
        || path.Contains(':')
        || path.Split('/', '\\').Any(segment => segment == "..");

    public static void Range(int value, int min, int max, string name)
    {
        if (value < min || value > max)
        {
            throw new InvalidRequestException($"{name} must be between {min} and {max}.");
        }
    }
}
