using System.Reflection;
using CorpusCli.Mcp.Tools;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace CorpusCli.Mcp.Server;

public sealed class CorpusMcpServer : ICorpusMcpServer
{
    public const string ServerName = "corpus";

    private const string Instructions =
        "Read-only research over a local copy of the CatholicCorpus text. Work in small steps: corpus_list to find real " +
        "paths, corpus_search to find exact lines, corpus_read to read around a match, corpus_provenance to learn where a " +
        "document came from and under what licence. Every line you quote must be cited by its path and line number. " +
        "If provenance is unknown, say so: do not assume a text is public domain. Results are capped and say when they " +
        "were cut, so narrow the scope or read further rather than assuming you saw everything.";

    private readonly SearchTool _search;
    private readonly ReadTool _read;
    private readonly ListTool _list;
    private readonly ProvenanceTool _provenance;

    public CorpusMcpServer(SearchTool search, ReadTool read, ListTool list, ProvenanceTool provenance)
    {
        _search = search ?? throw new ArgumentNullException(nameof(search));
        _read = read ?? throw new ArgumentNullException(nameof(read));
        _list = list ?? throw new ArgumentNullException(nameof(list));
        _provenance = provenance ?? throw new ArgumentNullException(nameof(provenance));
    }

    public Task RunStdioAsync(CancellationToken cancellationToken) =>
        RunAsync(new StdioServerTransport(ServerName), cancellationToken);

    public async Task RunAsync(ITransport transport, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transport);

        await using McpServer server = McpServer.Create(transport, CreateOptions());
        await server.RunAsync(cancellationToken).ConfigureAwait(false);
    }

    private McpServerOptions CreateOptions()
    {
        var tools = new McpServerPrimitiveCollection<McpServerTool>
        {
            Declare(_search, nameof(SearchTool.RunAsync), SearchTool.Name, SearchTool.Summary),
            Declare(_read, nameof(ReadTool.RunAsync), ReadTool.Name, ReadTool.Summary),
            Declare(_list, nameof(ListTool.RunAsync), ListTool.Name, ListTool.Summary),
            Declare(_provenance, nameof(ProvenanceTool.RunAsync), ProvenanceTool.Name, ProvenanceTool.Summary),
        };

        return new McpServerOptions
        {
            ServerInfo = new Implementation
            {
                Name = ServerName,
                Version = typeof(CorpusMcpServer).Assembly.GetName().Version?.ToString() ?? "0.0.0",
            },
            ServerInstructions = Instructions,
            ToolCollection = tools,
        };
    }

    // Every tool only reads the corpus: say so, so a client can allow the calls without asking each time.
    private static McpServerTool Declare(object target, string method, string name, string description)
    {
        MethodInfo info = target.GetType().GetMethod(method)
            ?? throw new InvalidOperationException($"Tool method {method} was not found.");

        return McpServerTool.Create(info, target, new McpServerToolCreateOptions
        {
            Name = name,
            Description = description,
            ReadOnly = true,
            Destructive = false,
            Idempotent = true,
            OpenWorld = false,
        });
    }
}
