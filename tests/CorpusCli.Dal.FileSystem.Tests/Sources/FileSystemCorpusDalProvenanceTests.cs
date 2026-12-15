using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;
using CorpusCli.Dal.FileSystem.Tests.Support;

namespace CorpusCli.Dal.FileSystem.Tests.Sources;

public class FileSystemCorpusDalProvenanceTests
{
    private const string Ccel = """{ "source_name": "CCEL", "source_url": "https://ccel.org", "license": "Public Domain", "attribution_required": false, "language": "English", "date_downloaded": "2026-03-31" }""";

    private static Task<ProvenanceResponse> Provenance(TempCorpus corpus, string path) =>
        corpus.CreateDal().ProvenanceAsync(new ProvenanceRequest(path), CancellationToken.None);

    [Fact]
    public async Task A_folder_sidecar_covers_documents_in_the_folders_below_it()
    {
        using var corpus = new TempCorpus();
        corpus.Add("05_ccel/_source.json", Ccel);
        corpus.Add("05_ccel/fathers/anf/vol1.txt", "text");

        ProvenanceResponse response = await Provenance(corpus, "05_ccel/fathers/anf/vol1.txt");

        Assert.Equal("05_ccel", response.Collection);
        Assert.NotNull(response.Provenance);
        Assert.Equal("CCEL", response.Provenance.SourceName);
        Assert.Equal("Public Domain", response.Provenance.License);
        Assert.False(response.Provenance.AttributionRequired);
        Assert.Equal("English", response.Provenance.Language);
        Assert.Equal("05_ccel/_source.json", response.Provenance.SidecarPath);
    }

    [Fact]
    public async Task The_nearest_folder_sidecar_wins_over_a_parent_one()
    {
        using var corpus = new TempCorpus();
        corpus.Add("c/_source.json", """{ "license": "Parent" }""");
        corpus.Add("c/sub/_source.json", """{ "license": "Child" }""");
        corpus.Add("c/sub/a.txt", "x");

        ProvenanceResponse response = await Provenance(corpus, "c/sub/a.txt");

        Assert.Equal("Child", response.Provenance!.License);
    }

    [Fact]
    public async Task A_per_work_sidecar_wins_over_the_folder_sidecar()
    {
        using var corpus = new TempCorpus();
        corpus.Add("c/_source.json", """{ "license": "Folder" }""");
        corpus.Add("c/work.source.json", """{ "license": "Work", "attribution_required": true, "attribution_text": "Thanks" }""");
        corpus.Add("c/work.txt", "x");

        ProvenanceResponse response = await Provenance(corpus, "c/work.txt");

        Assert.Equal("Work", response.Provenance!.License);
        Assert.True(response.Provenance.AttributionRequired);
        Assert.Equal("Thanks", response.Provenance.AttributionText);
    }

    [Fact]
    public async Task A_document_with_no_sidecar_is_reported_as_unknown()
    {
        using var corpus = new TempCorpus();
        corpus.Add("03_gutenberg/a.txt", "x");

        ProvenanceResponse response = await Provenance(corpus, "03_gutenberg/a.txt");

        Assert.Null(response.Provenance);
        Assert.Equal("03_gutenberg/a.txt", response.Path);
    }

    [Fact]
    public async Task A_sidecar_that_is_not_valid_json_is_skipped_in_favour_of_the_next_one_up()
    {
        using var corpus = new TempCorpus();
        corpus.Add("c/_source.json", """{ "license": "Parent" }""");
        corpus.Add("c/sub/_source.json", "{ not json");
        corpus.Add("c/sub/a.txt", "x");

        ProvenanceResponse response = await Provenance(corpus, "c/sub/a.txt");

        Assert.Equal("Parent", response.Provenance!.License);
    }

    [Fact]
    public async Task Values_the_sidecar_does_not_state_stay_null()
    {
        using var corpus = new TempCorpus();
        corpus.Add("c/_source.json", """{ "license": 7, "source_name": "Only this" }""");
        corpus.Add("c/a.txt", "x");

        ProvenanceResponse response = await Provenance(corpus, "c/a.txt");

        Assert.Equal("Only this", response.Provenance!.SourceName);
        Assert.Null(response.Provenance.License);
        Assert.Null(response.Provenance.AttributionRequired);
    }

    [Theory]
    [InlineData("missing.txt")]
    [InlineData("c")]
    [InlineData("c/_source.json")]
    [InlineData("../x.txt")]
    public async Task A_path_that_is_not_a_corpus_document_is_not_found(string path)
    {
        using var corpus = new TempCorpus();
        corpus.Add("c/_source.json", Ccel);
        corpus.Add("c/a.txt", "x");

        await Assert.ThrowsAsync<CorpusNotFoundException>(() => Provenance(corpus, path));
    }
}
