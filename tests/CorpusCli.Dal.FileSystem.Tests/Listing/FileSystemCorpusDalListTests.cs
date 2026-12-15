using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;
using CorpusCli.Dal.FileSystem.Tests.Support;

namespace CorpusCli.Dal.FileSystem.Tests.Listing;

public class FileSystemCorpusDalListTests
{
    private static Task<ListResponse> List(TempCorpus corpus, ListRequest request) =>
        corpus.CreateDal().ListAsync(request, CancellationToken.None);

    [Fact]
    public async Task No_path_lists_the_collections_at_the_root()
    {
        using var corpus = new TempCorpus();
        corpus.Add("05_ccel/a.txt", "x");
        corpus.Add("01_git_repos/b.txt", "x");
        corpus.Add("README.txt", "hello");

        ListResponse response = await List(corpus, new ListRequest());

        Assert.Equal(string.Empty, response.Path);
        Assert.Equal(["01_git_repos", "05_ccel", "README.txt"], response.Entries.Select(e => e.Path));
        Assert.Equal([true, true, false], response.Entries.Select(e => e.IsFolder));
        Assert.Equal(3, response.TotalEntries);
        Assert.False(response.Truncated);
    }

    [Fact]
    public async Task A_folder_lists_its_subfolders_first_then_only_corpus_documents_with_sizes()
    {
        using var corpus = new TempCorpus();
        corpus.Add("c/b.txt", "12345");
        corpus.Add("c/a.txt", "12");
        corpus.Add("c/_source.json", "{}");
        corpus.Add("c/data.bin", "x");
        corpus.Add("c/zfolder/x.txt", "x");

        ListResponse response = await List(corpus, new ListRequest("c"));

        Assert.Equal("c", response.Path);
        Assert.Equal(["c/zfolder", "c/a.txt", "c/b.txt"], response.Entries.Select(e => e.Path));
        Assert.Equal([null, 2L, 5L], response.Entries.Select(e => e.SizeBytes));
        Assert.Equal("a.txt", response.Entries[1].Name);
    }

    [Fact]
    public async Task The_entry_limit_cuts_the_list_and_the_total_still_counts_everything()
    {
        using var corpus = new TempCorpus();
        for (int i = 0; i < 5; i++)
        {
            corpus.Add($"c/{i}.txt", "x");
        }

        ListResponse response = await List(corpus, new ListRequest("c", MaxEntries: 2));

        Assert.Equal(2, response.Entries.Count);
        Assert.Equal(5, response.TotalEntries);
        Assert.True(response.Truncated);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("c/a.txt")]
    [InlineData("../x")]
    public async Task A_path_that_is_not_a_corpus_folder_is_not_found(string path)
    {
        using var corpus = new TempCorpus();
        corpus.Add("c/a.txt", "x");

        CorpusNotFoundException error = await Assert.ThrowsAsync<CorpusNotFoundException>(() => List(corpus, new ListRequest(path)));

        Assert.DoesNotContain(corpus.Root, error.Message);
    }
}
