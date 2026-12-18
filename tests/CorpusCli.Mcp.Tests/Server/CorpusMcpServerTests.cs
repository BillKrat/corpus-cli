using System.IO.Pipes;
using CorpusCli.Mcp.Server;
using CorpusCli.Mcp.Tests.Support;
using CorpusCli.Mcp.Tools;
using CorpusCli.Presenters.ViewModels;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace CorpusCli.Mcp.Tests.Server;

public class CorpusMcpServerTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    private static CorpusMcpServer CreateServer(FakeSearchPresenter? search = null) => new(
        new SearchTool(search ?? new FakeSearchPresenter()),
        new ReadTool(new FakeReadPresenter()),
        new ListTool(new FakeListPresenter()),
        new ProvenanceTool(new FakeProvenancePresenter()));

    // Serves a real client over in-memory pipes, then asks the client to do its work.
    private static async Task WithClientAsync(CorpusMcpServer server, Func<McpClient, Task> useClient)
    {
        using var cts = new CancellationTokenSource(Limit);
        using var clientToServer = new AnonymousPipeServerStream(PipeDirection.Out);
        using var serverInput = new AnonymousPipeClientStream(PipeDirection.In, clientToServer.ClientSafePipeHandle);
        using var serverToClient = new AnonymousPipeServerStream(PipeDirection.Out);
        using var clientInput = new AnonymousPipeClientStream(PipeDirection.In, serverToClient.ClientSafePipeHandle);

        Task serving = server.RunAsync(new StreamServerTransport(serverInput, serverToClient, "corpus"), cts.Token);

        await using (McpClient client = await McpClient.CreateAsync(new StreamClientTransport(clientToServer, clientInput), cancellationToken: cts.Token))
        {
            await useClient(client);
        }

        clientToServer.Dispose();
        await serving.WaitAsync(Limit);
    }

    [Fact]
    public async Task A_client_discovers_exactly_the_four_read_only_corpus_tools()
    {
        await WithClientAsync(CreateServer(), async client =>
        {
            IList<McpClientTool> tools = await client.ListToolsAsync();

            Assert.Equal(
                ["corpus_list", "corpus_provenance", "corpus_read", "corpus_search"],
                tools.Select(t => t.Name).Order(StringComparer.Ordinal));
            Assert.All(tools, t =>
            {
                Assert.Equal(true, t.ProtocolTool.Annotations?.ReadOnlyHint);
                Assert.Equal(false, t.ProtocolTool.Annotations?.DestructiveHint);
                Assert.Equal(false, t.ProtocolTool.Annotations?.OpenWorldHint);
                Assert.False(string.IsNullOrWhiteSpace(t.Description));
            });
        });
    }

    [Fact]
    public async Task The_server_instructions_ground_the_model_in_the_corpus_and_forbid_unasked_outside_knowledge()
    {
        await WithClientAsync(CreateServer(), async client =>
        {
            string instructions = client.ServerInstructions ?? string.Empty;

            Assert.Contains("only from what the corpus tools return", instructions);
            Assert.Contains("unless the user explicitly asks", instructions);
            Assert.Contains("not from the corpus", instructions);
            Assert.Contains("licence", instructions);
            Assert.Contains("Only .txt files are searched", instructions);
            Assert.Contains("does not mean the corpus has nothing", instructions);
            await Task.CompletedTask;
        });
    }

    [Fact]
    public async Task The_server_instructions_ask_for_a_cited_section_kept_apart_from_anything_beyond_the_corpus()
    {
        await WithClientAsync(CreateServer(), async client =>
        {
            string instructions = client.ServerInstructions ?? string.Empty;

            Assert.Contains("\"From the corpus\"", instructions);
            Assert.Contains("\"Beyond the corpus\"", instructions);
            Assert.Contains("path and line number", instructions);
            Assert.Contains("only if the user asked", instructions);
            Assert.Contains("Never put an uncited statement under \"From the corpus\"", instructions);
            await Task.CompletedTask;
        });
    }

    [Fact]
    public async Task The_server_instructions_give_a_concrete_answer_template_with_an_example_and_an_empty_case()
    {
        await WithClientAsync(CreateServer(), async client =>
        {
            string instructions = client.ServerInstructions ?? string.Empty;

            Assert.Contains("with no working notes before it", instructions);
            Assert.Contains("word for word", instructions);
            Assert.Contains("(01_git_repos/ebible/corpus/eng-engDRA.txt, line 23759)", instructions);
            Assert.Contains("must itself be quoted with its line, or left out", instructions);
            Assert.Contains("do not name a chapter and verse", instructions);
            Assert.Contains("start every sentence in it with \"Not from the corpus:\"", instructions);
            Assert.Contains("From the corpus: nothing found. Searched for:", instructions);
            await Task.CompletedTask;
        });
    }

    [Fact]
    public async Task The_search_tool_schema_requires_only_the_query_and_describes_each_option()
    {
        await WithClientAsync(CreateServer(), async client =>
        {
            McpClientTool search = (await client.ListToolsAsync()).Single(t => t.Name == "corpus_search");
            var schema = search.JsonSchema;

            Assert.Equal(["query"], schema.GetProperty("required").EnumerateArray().Select(e => e.GetString()));
            var properties = schema.GetProperty("properties");
            Assert.Equal(
                ["query", "regex", "exact", "scope", "contextLines", "maxMatches", "maxCharacters"],
                properties.EnumerateObject().Select(p => p.Name));
            Assert.All(properties.EnumerateObject(), p => Assert.True(p.Value.TryGetProperty("description", out _), p.Name));
        });
    }

    [Fact]
    public async Task Calling_a_tool_returns_the_view_text_and_passes_the_arguments_through()
    {
        var presenter = new FakeSearchPresenter(view => view.ShowResult(new SearchViewModel(
            [new SearchHitViewModel("c/a.txt", "c", 5, [new LineViewModel(5, "per se notum", true)])], 1, 1, 10, 0, false, TimeSpan.Zero)));

        await WithClientAsync(CreateServer(presenter), async client =>
        {
            CallToolResult result = await client.CallToolAsync(
                "corpus_search",
                new Dictionary<string, object?> { ["query"] = "per se notum", ["maxMatches"] = 3, ["exact"] = true });

            Assert.NotEqual(true, result.IsError);
            Assert.Contains("c/a.txt:5:per se notum", Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
        });

        Assert.Equal("per se notum", presenter.Received!.Query);
        Assert.Equal(3, presenter.Received.MaxMatches);
    }

    [Fact]
    public async Task A_business_error_reaches_the_client_as_a_flagged_tool_result_not_a_protocol_failure()
    {
        var presenter = new FakeSearchPresenter(view => view.ShowError(new ErrorViewModel(UseCaseOutcome.InvalidRequest, "The query must not be empty.")));

        await WithClientAsync(CreateServer(presenter), async client =>
        {
            CallToolResult result = await client.CallToolAsync("corpus_search", new Dictionary<string, object?> { ["query"] = string.Empty });

            Assert.True(result.IsError);
            Assert.Equal("Error: The query must not be empty.", Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
        });
    }

    [Fact]
    public async Task An_unexpected_fault_reveals_nothing_internal()
    {
        var presenter = new FakeSearchPresenter(_ => throw new InvalidOperationException(@"secret C:\Users\someone\corpus"));

        await WithClientAsync(CreateServer(presenter), async client =>
        {
            CallToolResult result = await client.CallToolAsync("corpus_search", new Dictionary<string, object?> { ["query"] = "x" });

            Assert.True(result.IsError);
            string text = Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;
            Assert.DoesNotContain("secret", text);
            Assert.DoesNotContain("Users", text);
        });
    }
}
