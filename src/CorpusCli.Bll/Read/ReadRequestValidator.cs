using CorpusCli.Bll.Search;
using CorpusCli.Bll.Validation;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;

namespace CorpusCli.Bll.Read;

/// <summary>Business rules for a read request. Every failure is an <see cref="InvalidRequestException"/> with a plain message.</summary>
internal static class ReadRequestValidator
{
    public const int MaxLineCount = 500;

    public static void Validate(ReadRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Path))
        {
            throw new InvalidRequestException("The path is empty. Give the corpus-relative path of a document, as shown by a search.");
        }

        RequestRules.ValidatePath(request.Path, "path", "05_ccel/summa.txt");
        RequestRules.Range(request.StartLine, 1, int.MaxValue, "StartLine");
        RequestRules.Range(request.LineCount, 1, MaxLineCount, "LineCount");
        RequestRules.Range(request.MaxCharacters, SearchLimits.MinCharacters, SearchLimits.MaxCharactersCeiling, "MaxCharacters");
    }
}
