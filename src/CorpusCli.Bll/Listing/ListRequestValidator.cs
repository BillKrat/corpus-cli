using CorpusCli.Bll.Search;
using CorpusCli.Bll.Validation;
using CorpusCli.Core.Messages;

namespace CorpusCli.Bll.Listing;

/// <summary>Business rules for a list request. Every failure is an <see cref="Core.Exceptions.InvalidRequestException"/> with a plain message.</summary>
internal static class ListRequestValidator
{
    public const int MaxEntriesCeiling = 500;

    public static void Validate(ListRequest request)
    {
        if (request.Path is not null)
        {
            RequestRules.ValidatePath(request.Path, "path", "05_ccel");
        }

        RequestRules.Range(request.MaxEntries, 1, MaxEntriesCeiling, "MaxEntries");
        RequestRules.Range(request.MaxCharacters, SearchLimits.MinCharacters, SearchLimits.MaxCharactersCeiling, "MaxCharacters");
    }
}
