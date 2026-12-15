using CorpusCli.Core.Messages;
using CorpusCli.Mcp.Tests.Support;
using CorpusCli.Mcp.Tools;
using CorpusCli.Presenters.ViewModels;
using ModelContextProtocol.Protocol;

namespace CorpusCli.Mcp.Tests.Tools;

public class ToolTests
{
    private static string TextOf(CallToolResult result) => Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;

    [Fact]
    public async Task Search_with_only_a_query_uses_a_literal_folded_search_over_the_whole_corpus()
    {
        var presenter = new FakeSearchPresenter();

        await new SearchTool(presenter).RunAsync("per se notum");

        SearchRequest request = presenter.Received!;
        Assert.Equal("per se notum", request.Query);
        Assert.Equal(SearchKind.Literal, request.Kind);
        Assert.Equal(TextFolding.CaseAndDiacritics, request.Folding);
        Assert.Null(request.Scope);
        Assert.Equal(new SearchRequest("x").ContextLines, request.ContextLines);
        Assert.Equal(new SearchRequest("x").MaxMatches, request.MaxMatches);
        Assert.Equal(new SearchRequest("x").MaxCharacters, request.MaxCharacters);
    }

    [Fact]
    public async Task Search_passes_every_option_the_model_supplies()
    {
        var presenter = new FakeSearchPresenter();

        await new SearchTool(presenter).RunAsync("a.b", regex: true, exact: true, scope: "05_ccel", contextLines: 4, maxMatches: 7, maxCharacters: 5000);

        SearchRequest request = presenter.Received!;
        Assert.Equal(SearchKind.Regex, request.Kind);
        Assert.Equal(TextFolding.None, request.Folding);
        Assert.Equal("05_ccel", request.Scope);
        Assert.Equal(4, request.ContextLines);
        Assert.Equal(7, request.MaxMatches);
        Assert.Equal(5000, request.MaxCharacters);
    }

    [Fact]
    public async Task A_blank_scope_means_the_whole_corpus()
    {
        var presenter = new FakeSearchPresenter();

        await new SearchTool(presenter).RunAsync("x", scope: "   ");

        Assert.Null(presenter.Received!.Scope);
    }

    [Fact]
    public async Task A_search_reply_is_the_text_the_view_produced_and_is_not_flagged_as_an_error()
    {
        var presenter = new FakeSearchPresenter(view => view.ShowResult(new SearchViewModel([], 0, 0, 3, 0, false, TimeSpan.Zero)));

        CallToolResult result = await new SearchTool(presenter).RunAsync("x");

        Assert.NotEqual(true, result.IsError);
        Assert.StartsWith("Summary: 0 matching lines", TextOf(result));
    }

    [Fact]
    public async Task A_business_failure_becomes_a_flagged_reply_with_the_safe_message()
    {
        var presenter = new FakeSearchPresenter(view => view.ShowError(new ErrorViewModel(UseCaseOutcome.InvalidRequest, "The query must not be empty.")));

        CallToolResult result = await new SearchTool(presenter).RunAsync(string.Empty);

        Assert.True(result.IsError);
        Assert.Equal("Error: The query must not be empty.", TextOf(result));
    }

    [Fact]
    public async Task Read_defaults_come_from_the_request_and_supplied_values_override_them()
    {
        var defaults = new FakeReadPresenter();
        var supplied = new FakeReadPresenter();

        await new ReadTool(defaults).RunAsync("a.txt");
        await new ReadTool(supplied).RunAsync("a.txt", startLine: 40, lineCount: 9, maxCharacters: 2000);

        Assert.Equal(new ReadRequest("a.txt"), defaults.Received);
        Assert.Equal(new ReadRequest("a.txt") { StartLine = 40, LineCount = 9, MaxCharacters = 2000 }, supplied.Received);
    }

    [Fact]
    public async Task List_with_no_path_lists_the_corpus_root()
    {
        var presenter = new FakeListPresenter();

        await new ListTool(presenter).RunAsync(maxEntries: 3);

        Assert.Equal(3, presenter.Received!.MaxEntries);
        Assert.True(string.IsNullOrEmpty(presenter.Received.Path));
    }

    [Fact]
    public async Task Provenance_asks_about_the_path_it_was_given()
    {
        var presenter = new FakeProvenancePresenter(view => view.ShowResult(new ProvenanceViewModel("a.txt", string.Empty, [])));

        CallToolResult result = await new ProvenanceTool(presenter).RunAsync("a.txt");

        Assert.Equal("a.txt", presenter.Received!.Path);
        Assert.Contains("unknown", TextOf(result));
    }
}
