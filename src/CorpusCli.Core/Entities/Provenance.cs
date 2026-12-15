namespace CorpusCli.Core.Entities;

/// <summary>
/// Where a document came from and on what terms it may be used, as recorded by the corpus's own sidecar file.
/// Every value is exactly as recorded; nothing here is inferred. A value the sidecar does not give is null.
/// </summary>
/// <param name="SourceName">Name of the source collection or work.</param>
/// <param name="SourceUrl">Where the text was obtained.</param>
/// <param name="License">The licence as stated, for example "Public Domain".</param>
/// <param name="LicenseDetails">The sidecar's explanation of the licence.</param>
/// <param name="AttributionRequired">Whether the licence requires attribution, when stated.</param>
/// <param name="AttributionText">The attribution to give, when stated.</param>
/// <param name="Language">Language of the text, when stated.</param>
/// <param name="DateDownloaded">When the corpus took the text, when stated.</param>
/// <param name="SidecarPath">Corpus-relative path of the sidecar the values came from.</param>
public sealed record Provenance(
    string? SourceName,
    string? SourceUrl,
    string? License,
    string? LicenseDetails,
    bool? AttributionRequired,
    string? AttributionText,
    string? Language,
    string? DateDownloaded,
    string SidecarPath);
