using CorpusCli.Mcp.Views;
using CorpusCli.Presenters.ViewModels;

namespace CorpusCli.Mcp.Tests.Views;

public class McpViewsTests
{
    private static string[] Lines(string text) => text.ReplaceLineEndings("\n").Split('\n');

    [Fact]
    public void A_search_shows_matches_and_context_with_citations_then_the_totals()
    {
        var view = new McpSearchView();

        view.ShowResult(new SearchViewModel(
            [
                new SearchHitViewModel("c/a.txt", "c", 5, [new LineViewModel(4, "before", false), new LineViewModel(5, "the match", true)]),
                new SearchHitViewModel("c/b.txt", "c", 9, [new LineViewModel(9, "another", true)]),
            ],
            TotalMatches: 2,
            FilesWithMatches: 2,
            FilesScanned: 40,
            FilesSkipped: 0,
            Truncated: false,
            Elapsed: TimeSpan.FromSeconds(1.5)));

        Assert.False(view.Reply!.IsError);
        Assert.Equal(
            ["c/a.txt-4-before", "c/a.txt:5:the match", "--", "c/b.txt:9:another", string.Empty, "Summary: 2 matching lines in 2 files; 40 files scanned in 1.5 s."],
            Lines(view.Reply.Text));
    }

    [Fact]
    public void A_cut_search_tells_the_model_it_is_incomplete()
    {
        var view = new McpSearchView();

        view.ShowResult(new SearchViewModel([new SearchHitViewModel("a.txt", string.Empty, 1, [new LineViewModel(1, "x", true)])], 900, 59, 5269, 3, Truncated: true, TimeSpan.FromSeconds(6)));

        Assert.Contains("900 matching lines", view.Reply!.Text);
        Assert.Contains("Showing the first 1 hits only", view.Reply.Text);
        Assert.Contains("3 files could not be read", view.Reply.Text);
    }

    [Fact]
    public void A_search_with_no_hits_is_not_an_error_and_starts_with_the_summary()
    {
        var view = new McpSearchView();

        view.ShowResult(new SearchViewModel([], 0, 0, 12, 0, false, TimeSpan.Zero));

        Assert.False(view.Reply!.IsError);
        Assert.StartsWith("Summary: 0 matching lines", view.Reply.Text);
    }

    [Fact]
    public void A_search_with_no_hits_tells_the_model_not_to_conclude_absence_or_answer_from_its_own_knowledge()
    {
        var view = new McpSearchView();

        view.ShowResult(new SearchViewModel([], 0, 0, 12, 0, false, TimeSpan.Zero));

        string text = view.Reply!.Text;
        Assert.Contains("does not mean the corpus has nothing", text);
        Assert.Contains("Only .txt files are searched", text);
        Assert.Contains("one line at a time", text);
        Assert.Contains("unless the user explicitly asks", text);
        Assert.Contains("not from the corpus", text);
    }

    [Fact]
    public void A_search_with_hits_carries_no_no_match_note()
    {
        var view = new McpSearchView();

        view.ShowResult(new SearchViewModel([new SearchHitViewModel("a.txt", string.Empty, 1, [new LineViewModel(1, "x", true)])], 1, 1, 12, 0, false, TimeSpan.Zero));

        Assert.DoesNotContain("does not mean", view.Reply!.Text);
    }

    [Fact]
    public void Control_characters_in_corpus_text_cannot_break_a_record_or_smuggle_escape_codes()
    {
        var view = new McpSearchView();

        view.ShowResult(new SearchViewModel(
            [new SearchHitViewModel("odd\nname.txt", string.Empty, 1, [new LineViewModel(1, "a\u001b[31mb\tc\r", true)])],
            1, 1, 1, 0, false, TimeSpan.Zero));

        string first = Lines(view.Reply!.Text)[0];
        Assert.Equal("odd\\nname.txt:1:a\\u001b[31mb\tc\\r", first);
    }

    [Fact]
    public void A_read_shows_every_line_with_its_citation_and_where_to_continue()
    {
        var view = new McpReadView();

        view.ShowResult(new ReadViewModel("c/a.txt", "c", [new LineViewModel(3, "alpha", false), new LineViewModel(4, "beta", false)], TotalLines: 10, Truncated: true, Elapsed: TimeSpan.Zero));

        Assert.Equal(
            ["c/a.txt:3:alpha", "c/a.txt:4:beta", string.Empty],
            Lines(view.Reply!.Text).Take(3));
        Assert.Contains("lines 3 to 4 of 10", view.Reply.Text);
        Assert.Contains("Continue with startLine 5", view.Reply.Text);
        Assert.Contains("Cut to the character budget", view.Reply.Text);
    }

    [Fact]
    public void The_last_lines_of_a_document_offer_no_continuation()
    {
        var view = new McpReadView();

        view.ShowResult(new ReadViewModel("a.txt", string.Empty, [new LineViewModel(9, "z", false)], 9, false, TimeSpan.Zero));

        Assert.DoesNotContain("Continue", view.Reply!.Text);
    }

    [Fact]
    public void A_listing_shows_folders_with_a_slash_and_documents_with_their_size()
    {
        var view = new McpListView();

        view.ShowResult(new ListViewModel(
            "c",
            [new EntryViewModel("c/sub", "sub", true, null), new EntryViewModel("c/a.txt", "a.txt", false, 12)],
            TotalEntries: 9,
            Truncated: true,
            Elapsed: TimeSpan.Zero));

        string[] lines = Lines(view.Reply!.Text);
        Assert.Equal("c/sub/", lines[0]);
        Assert.Equal("c/a.txt\t12 bytes", lines[1]);
        Assert.Contains("9 entries in c.", view.Reply.Text);
        Assert.Contains("Showing the first 2 only", view.Reply.Text);
    }

    [Fact]
    public void Known_provenance_lists_what_the_corpus_states()
    {
        var view = new McpProvenanceView();

        view.ShowResult(new ProvenanceViewModel("c/a.txt", "c", [new ProvenanceFieldViewModel("Source", "CCEL"), new ProvenanceFieldViewModel("Licence", "Public Domain")]));

        Assert.Equal(["Document: c/a.txt", "Source: CCEL", "Licence: Public Domain"], Lines(view.Reply!.Text));
        Assert.False(view.Reply.IsError);
    }

    [Fact]
    public void Unknown_provenance_says_unknown_and_warns_against_assuming_public_domain()
    {
        var view = new McpProvenanceView();

        view.ShowResult(new ProvenanceViewModel("a.txt", string.Empty, []));

        Assert.Contains("unknown", view.Reply!.Text);
        Assert.Contains("Do not assume it is public domain", view.Reply.Text);
        Assert.DoesNotContain("Licence:", view.Reply.Text);
    }

    [Fact]
    public void Every_view_turns_a_failure_into_a_flagged_reply_with_a_safe_message()
    {
        var error = new ErrorViewModel(UseCaseOutcome.NotFound, "Document not found in the corpus: x\ny");
        var search = new McpSearchView();
        var read = new McpReadView();
        var list = new McpListView();
        var provenance = new McpProvenanceView();

        search.ShowError(error);
        read.ShowError(error);
        list.ShowError(error);
        provenance.ShowError(error);

        foreach (ToolReply? reply in new[] { search.Reply, read.Reply, list.Reply, provenance.Reply })
        {
            Assert.True(reply!.IsError);
            Assert.Equal("Error: Document not found in the corpus: x\\ny", reply.Text);
        }
    }
}
