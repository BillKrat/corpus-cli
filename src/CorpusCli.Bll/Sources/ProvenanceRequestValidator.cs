using CorpusCli.Bll.Validation;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;

namespace CorpusCli.Bll.Sources;

/// <summary>Business rules for a provenance request. Every failure is an <see cref="InvalidRequestException"/> with a plain message.</summary>
internal static class ProvenanceRequestValidator
{
    public static void Validate(ProvenanceRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Path))
        {
            throw new InvalidRequestException("The path is empty. Give the corpus-relative path of a document, as shown by a search.");
        }

        RequestRules.ValidatePath(request.Path, "path", "05_ccel/summa.txt");
    }
}
