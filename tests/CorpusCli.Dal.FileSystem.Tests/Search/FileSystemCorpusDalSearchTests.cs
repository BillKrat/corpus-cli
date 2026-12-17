using CorpusCli.Core.Entities;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;
using CorpusCli.Dal.FileSystem.Search;
using CorpusCli.Dal.FileSystem.Tests.Support;

namespace CorpusCli.Dal.FileSystem.Tests.Search;

public class FileSystemCorpusDalSearchTests
{
    private static Task<SearchResponse> Search(TempCorpus corpus, SearchRequest request) =>
        corpus.CreateDal().SearchAsync(request, CancellationToken.None);

    [Fact]
    public async Task Finds_a_literal_with_line_numbers_context_and_citation()
    {
        using var corpus = new TempCorpus();
        corpus.Add("05_ccel/summa.txt", "one", "two", "Utrum Deus sit", "four", "five");

        SearchResponse response = await Search(corpus, new SearchRequest("deus sit", ContextLines: 1));

        SearchHit hit = Assert.Single(response.Hits);
        Assert.Equal(3, hit.MatchLine);
        Assert.Equal("Utrum Deus sit", hit.Line);
        Assert.Equal(["two"], hit.Before);
        Assert.Equal(["four"], hit.After);
        Assert.Equal(new Citation("05_ccel/summa.txt", "05_ccel", 2, 4), hit.Citation);
        Assert.Equal(1, response.TotalMatches);
        Assert.False(response.Truncated);
    }

    [Fact]
    public async Task Context_is_cut_short_at_the_edges_of_the_file()
    {
        using var corpus = new TempCorpus();
        corpus.Add("a.txt", "match", "next");

        SearchResponse response = await Search(corpus, new SearchRequest("match", ContextLines: 5));

        SearchHit hit = Assert.Single(response.Hits);
        Assert.Empty(hit.Before);
        Assert.Equal(["next"], hit.After);
        Assert.Equal(new Citation("a.txt", string.Empty, 1, 2), hit.Citation);
    }

    [Theory]
    [InlineData("aeterna")]
    [InlineData("æterna")]
    [InlineData("AETERNA")]
    public async Task Folded_search_ignores_case_accents_and_ligatures(string query)
    {
        using var corpus = new TempCorpus();
        corpus.Add("a.txt", "Lex æterna est", "lex aeterna est", "lex Æterna", "lex aetérna", "lex et", "unrelated");

        SearchResponse response = await Search(corpus, new SearchRequest(query, ContextLines: 0));

        Assert.Equal(4, response.TotalMatches);
    }

    [Fact]
    public async Task Folded_search_treats_final_and_medial_sigma_alike_and_matches_accented_greek()
    {
        using var corpus = new TempCorpus();
        corpus.Add("greek.txt", "ὁ λόγος ἦν", "ο λογοσ");

        SearchResponse response = await Search(corpus, new SearchRequest("λογος", ContextLines: 0));

        Assert.Equal(2, response.TotalMatches);
    }

    [Fact]
    public async Task Folded_search_matches_the_long_s()
    {
        using var corpus = new TempCorpus();
        corpus.Add("old.txt", "Deuſ ſit");

        SearchResponse response = await Search(corpus, new SearchRequest("deus sit", ContextLines: 0));

        Assert.Equal(1, response.TotalMatches);
    }

    [Fact]
    public async Task Exact_search_respects_case_and_accents()
    {
        using var corpus = new TempCorpus();
        corpus.Add("a.txt", "Lex æterna", "lex aeterna", "LEX AETERNA");

        SearchResponse response = await Search(corpus, new SearchRequest("lex aeterna", Folding: TextFolding.None, ContextLines: 0));

        SearchHit hit = Assert.Single(response.Hits);
        Assert.Equal(2, hit.MatchLine);
    }

    [Fact]
    public async Task Regex_search_matches_a_pattern_and_ignores_case_when_folding()
    {
        using var corpus = new TempCorpus();
        corpus.Add("a.txt", "Quaestio 12", "quaestio 7", "Articulus 3");

        SearchResponse response = await Search(corpus, new SearchRequest(@"^quaestio \d+$", Kind: SearchKind.Regex, ContextLines: 0));

        Assert.Equal(2, response.TotalMatches);
    }

    [Fact]
    public async Task An_invalid_regex_is_an_invalid_request()
    {
        using var corpus = new TempCorpus();
        corpus.Add("a.txt", "x");

        await Assert.ThrowsAsync<InvalidRequestException>(
            () => Search(corpus, new SearchRequest("(unclosed", Kind: SearchKind.Regex)));
    }

    [Fact]
    public async Task A_query_made_only_of_accent_marks_is_an_invalid_request()
    {
        using var corpus = new TempCorpus();
        corpus.Add("a.txt", "x");

        await Assert.ThrowsAsync<InvalidRequestException>(
            () => Search(corpus, new SearchRequest("\u0301")));
    }

    [Fact]
    public async Task Results_are_ordered_by_path_and_capped_but_the_total_is_complete()
    {
        using var corpus = new TempCorpus();
        corpus.Add("b/two.txt", "hit", "hit");
        corpus.Add("a/one.txt", "hit");
        corpus.Add("c/three.txt", "hit", "hit", "hit");

        SearchResponse response = await Search(corpus, new SearchRequest("hit", MaxMatches: 3, ContextLines: 0));

        Assert.Equal(6, response.TotalMatches);
        Assert.Equal(3, response.FilesWithMatches);
        Assert.True(response.Truncated);
        Assert.Equal(
            ["a/one.txt:1", "b/two.txt:1", "b/two.txt:2"],
            response.Hits.Select(h => $"{h.Citation.Path}:{h.MatchLine}"));
    }

    [Fact]
    public async Task The_same_search_gives_the_same_answer_every_time()
    {
        using var corpus = new TempCorpus();
        for (int i = 0; i < 40; i++)
        {
            corpus.Add($"c{i % 4}/f{i:00}.txt", "alpha", "beta alpha", "gamma");
        }

        SearchRequest request = new("alpha", MaxMatches: 25, ContextLines: 1);
        SearchResponse first = await Search(corpus, request);
        SearchResponse second = await Search(corpus, request);

        Assert.Equal(first.Hits.Select(h => h.Citation), second.Hits.Select(h => h.Citation));
        Assert.Equal(80, first.TotalMatches);
        Assert.Equal(40, first.FilesScanned);
    }

    [Fact]
    public async Task Only_files_with_a_corpus_extension_are_read()
    {
        using var corpus = new TempCorpus();
        corpus.Add("a.txt", "needle");
        corpus.Add("a.json", "needle");
        corpus.Add("a.TXT.bak", "needle");

        SearchResponse response = await Search(corpus, new SearchRequest("needle"));

        Assert.Equal(1, response.FilesScanned);
    }

    [Fact]
    public async Task Extensions_can_be_opted_in()
    {
        using var corpus = new TempCorpus();
        corpus.Add("a.txt", "needle");
        corpus.Add("b.xml", "needle");

        FileSystemCorpusDal dal = corpus.CreateDal(o => o.Extensions.Add(".xml"));
        SearchResponse response = await dal.SearchAsync(new SearchRequest("needle"), CancellationToken.None);

        Assert.Equal(2, response.FilesScanned);
    }

    [Fact]
    public async Task A_very_long_line_is_cut_around_the_match()
    {
        using var corpus = new TempCorpus();
        string line = new string('a', 3_000) + " NEEDLE " + new string('b', 3_000);
        corpus.Add("big.txt", line);

        SearchResponse response = await Search(corpus, new SearchRequest("needle", ContextLines: 0));

        SearchHit hit = Assert.Single(response.Hits);
        Assert.Contains("NEEDLE", hit.Line);
        Assert.True(hit.Line.Length <= 502);
        Assert.StartsWith("…", hit.Line);
        Assert.EndsWith("…", hit.Line);
    }

    [Fact]
    public async Task A_long_line_with_accents_still_shows_the_match()
    {
        using var corpus = new TempCorpus();
        string line = string.Concat(Enumerable.Repeat("éé", 1_500)) + " Lex æterna " + string.Concat(Enumerable.Repeat("óó", 1_500));
        corpus.Add("big.txt", line);

        SearchResponse response = await Search(corpus, new SearchRequest("lex aeterna", ContextLines: 0));

        SearchHit hit = Assert.Single(response.Hits);
        Assert.Contains("Lex æterna", hit.Line);
    }

    [Fact]
    public async Task Scope_limits_the_search_to_a_folder_or_a_file()
    {
        using var corpus = new TempCorpus();
        corpus.Add("05_ccel/a.txt", "needle");
        corpus.Add("05_ccel/sub/b.txt", "needle");
        corpus.Add("06_other/c.txt", "needle");

        SearchResponse folder = await Search(corpus, new SearchRequest("needle", Scope: "05_ccel"));
        SearchResponse file = await Search(corpus, new SearchRequest("needle", Scope: "05_ccel/sub/b.txt"));

        Assert.Equal(2, folder.TotalMatches);
        Assert.Equal(1, file.TotalMatches);
        Assert.Equal("05_ccel/sub/b.txt", Assert.Single(file.Hits).Citation.Path);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("05_ccel/missing.txt")]
    [InlineData("../outside")]
    [InlineData("05_ccel/../../outside")]
    public async Task A_scope_that_does_not_exist_or_escapes_is_not_found(string scope)
    {
        using var corpus = new TempCorpus();
        corpus.Add("05_ccel/a.txt", "needle");

        await Assert.ThrowsAsync<CorpusNotFoundException>(() => Search(corpus, new SearchRequest("needle", Scope: scope)));
    }

    [Fact]
    public async Task A_missing_or_unset_corpus_folder_is_unavailable_without_leaking_the_path()
    {
        var dal = new FileSystemCorpusDal(new Options.FileSystemCorpusOptions { RootPath = Path.Combine(Path.GetTempPath(), "does-not-exist-" + Guid.NewGuid().ToString("N")) });
        var unset = new FileSystemCorpusDal(new Options.FileSystemCorpusOptions());

        CorpusUnavailableException missing = await Assert.ThrowsAsync<CorpusUnavailableException>(
            () => dal.SearchAsync(new SearchRequest("x"), CancellationToken.None));
        await Assert.ThrowsAsync<CorpusUnavailableException>(
            () => unset.SearchAsync(new SearchRequest("x"), CancellationToken.None));

        Assert.DoesNotContain(Path.GetTempPath(), missing.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_missing_corpus_folder_tells_a_folder_picker_user_what_to_do()
    {
        var dal = new FileSystemCorpusDal(new Options.FileSystemCorpusOptions { RootPath = Path.Combine(Path.GetTempPath(), "does-not-exist-" + Guid.NewGuid().ToString("N")) });

        CorpusUnavailableException error = await Assert.ThrowsAsync<CorpusUnavailableException>(
            () => dal.SearchAsync(new SearchRequest("x"), CancellationToken.None));

        Assert.Contains("Browse", error.Message);
        Assert.Contains("full path", error.Message);
        Assert.Contains("~", error.Message);
        Assert.Contains("CORPUS_ROOT", error.Message);
    }

    [Fact]
    public async Task A_corpus_folder_with_no_text_files_is_an_error_not_an_empty_result()
    {
        using var corpus = new TempCorpus();

        CorpusUnavailableException error = await Assert.ThrowsAsync<CorpusUnavailableException>(() => Search(corpus, new SearchRequest("needle")));

        Assert.Contains("no .txt files", error.Message);
        Assert.Contains("Only .txt files are searched", error.Message);
    }

    [Fact]
    public async Task A_corpus_folder_holding_only_other_file_types_is_the_same_error()
    {
        using var corpus = new TempCorpus();
        corpus.Add("notes.md", "needle");
        corpus.Add("page.html", "needle");

        CorpusUnavailableException error = await Assert.ThrowsAsync<CorpusUnavailableException>(() => Search(corpus, new SearchRequest("needle")));

        Assert.Contains("no .txt files", error.Message);
    }

    [Fact]
    public async Task A_scope_with_no_text_files_is_an_error_naming_the_scope()
    {
        using var corpus = new TempCorpus();
        corpus.Add("a.txt", "needle");
        corpus.Add("05_ccel/readme.md", "needle");

        CorpusUnavailableException error = await Assert.ThrowsAsync<CorpusUnavailableException>(
            () => Search(corpus, new SearchRequest("needle", Scope: "05_ccel")));

        Assert.Contains("05_ccel", error.Message);
        Assert.Contains("no .txt files", error.Message);
    }

    [Fact]
    public async Task A_folder_with_text_files_and_no_match_is_still_a_normal_empty_result()
    {
        using var corpus = new TempCorpus();
        corpus.Add("a.txt", "something else");

        SearchResponse response = await Search(corpus, new SearchRequest("needle"));

        Assert.Equal(0, response.TotalMatches);
        Assert.Equal(1, response.FilesScanned);
    }

    [Fact]
    public async Task A_cancelled_search_throws_instead_of_returning_partial_results()
    {
        using var corpus = new TempCorpus();
        corpus.Add("a.txt", "needle");
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => corpus.CreateDal().SearchAsync(new SearchRequest("needle"), cancelled.Token));
    }

    [Fact]
    public async Task File_names_with_newlines_and_tabs_are_searched_and_cited()
    {
        // Windows cannot create such names; the corpus has 14 of them, so this runs wherever the file system allows it.
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        using var corpus = new TempCorpus();
        corpus.Add("02_corpus_corporum/In librum B.\n\tDionysii.txt", "needle");

        SearchResponse response = await Search(corpus, new SearchRequest("needle"));

        Assert.Equal("02_corpus_corporum/In librum B.\n\tDionysii.txt", Assert.Single(response.Hits).Citation.Path);
    }

    [Fact]
    public async Task Symbolic_links_are_not_followed()
    {
        using var corpus = new TempCorpus();
        corpus.Add("real/a.txt", "needle");
        using var outside = new TempCorpus();
        outside.Add("secret.txt", "needle");

        try
        {
            Directory.CreateSymbolicLink(Path.Combine(corpus.Root, "link"), outside.Root);
            File.CreateSymbolicLink(Path.Combine(corpus.Root, "real", "link.txt"), Path.Combine(outside.Root, "secret.txt"));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            return; // creating links needs a privilege some machines lack
        }

        SearchResponse all = await Search(corpus, new SearchRequest("needle"));

        Assert.Equal(1, all.TotalMatches);
        await Assert.ThrowsAsync<CorpusNotFoundException>(() => Search(corpus, new SearchRequest("needle", Scope: "link")));
    }
}
