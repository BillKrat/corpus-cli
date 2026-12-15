using CorpusCli.Core.Entities;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;
using CorpusCli.Dal.FileSystem.Tests.Support;

namespace CorpusCli.Dal.FileSystem.Tests.Read;

public class FileSystemCorpusDalReadTests
{
    private static Task<ReadResponse> Read(TempCorpus corpus, ReadRequest request) =>
        corpus.CreateDal().ReadAsync(request, CancellationToken.None);

    [Fact]
    public async Task Returns_the_requested_lines_with_a_citation_and_the_total()
    {
        using var corpus = new TempCorpus();
        corpus.Add("05_ccel/summa.txt", "one", "two", "three", "four", "five");

        ReadResponse response = await Read(corpus, new ReadRequest("05_ccel/summa.txt", StartLine: 2, LineCount: 3));

        Assert.Equal(["two", "three", "four"], response.Lines);
        Assert.Equal(new Citation("05_ccel/summa.txt", "05_ccel", 2, 4), response.Citation);
        Assert.Equal(5, response.TotalLines);
    }

    [Fact]
    public async Task A_range_past_the_end_is_clipped_to_the_last_line()
    {
        using var corpus = new TempCorpus();
        corpus.Add("a.txt", "one", "two", "three");

        ReadResponse response = await Read(corpus, new ReadRequest("a.txt", StartLine: 2, LineCount: 100));

        Assert.Equal(["two", "three"], response.Lines);
        Assert.Equal(new Citation("a.txt", string.Empty, 2, 3), response.Citation);
    }

    [Fact]
    public async Task A_start_past_the_end_returns_no_lines_and_the_total()
    {
        using var corpus = new TempCorpus();
        corpus.Add("a.txt", "one", "two");

        ReadResponse response = await Read(corpus, new ReadRequest("a.txt", StartLine: 9));

        Assert.Empty(response.Lines);
        Assert.Equal(2, response.TotalLines);
    }

    [Fact]
    public async Task Lines_are_numbered_as_the_search_numbers_them()
    {
        using var corpus = new TempCorpus();
        corpus.Add("a.txt", "x", "y", "needle here", "z");

        SearchResponse found = await corpus.CreateDal().SearchAsync(new SearchRequest("needle"), CancellationToken.None);
        int line = found.Hits[0].MatchLine;
        ReadResponse response = await Read(corpus, new ReadRequest("a.txt", StartLine: line, LineCount: 1));

        Assert.Equal(["needle here"], response.Lines);
    }

    [Fact]
    public async Task A_very_long_line_is_cut_to_the_character_budget()
    {
        using var corpus = new TempCorpus();
        corpus.Add("a.txt", new string('a', 5_000));

        ReadResponse response = await Read(corpus, new ReadRequest("a.txt", MaxCharacters: 1_000));

        Assert.True(response.Lines[0].Length <= 1_002);
    }

    [Theory]
    [InlineData("missing.txt")]
    [InlineData("folder")]
    [InlineData("folder/data.bin")]
    [InlineData("../outside.txt")]
    public async Task A_path_that_is_not_a_corpus_document_is_not_found(string path)
    {
        using var corpus = new TempCorpus();
        corpus.Add("folder/data.bin", "bytes");
        corpus.Add("folder/ok.txt", "fine");

        CorpusNotFoundException error = await Assert.ThrowsAsync<CorpusNotFoundException>(
            () => Read(corpus, new ReadRequest(path)));

        Assert.DoesNotContain(corpus.Root, error.Message);
    }

    [Fact]
    public async Task A_missing_corpus_folder_is_unavailable_without_naming_the_path()
    {
        var dal = new FileSystem.Search.FileSystemCorpusDal(new FileSystem.Options.FileSystemCorpusOptions { RootPath = Path.Combine(Path.GetTempPath(), "corpuscli-nope-" + Guid.NewGuid().ToString("N")) });

        CorpusUnavailableException error = await Assert.ThrowsAsync<CorpusUnavailableException>(
            () => dal.ReadAsync(new ReadRequest("a.txt"), CancellationToken.None));

        Assert.DoesNotContain("corpuscli-nope", error.Message);
    }
}
