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
        "were cut, so narrow the scope or read further rather than assuming you saw everything. " +
        "Ground rules: answer only from what the corpus tools return. Do not add facts, quotations, translations, dates, " +
        "attributions or interpretations from your own training knowledge unless the user explicitly asks for them, and if " +
        "you do, say plainly that this part is not from the corpus. State a licence or source only if corpus_provenance " +
        "reported it; a licence you recall from memory is not a corpus fact. Finding nothing does not mean the corpus has " +
        "nothing on the topic: Only .txt files are searched, one line at a time, and spellings vary (for example i/j and " +
        "u/v in Latin), so try other wording and say what you tried before telling the user nothing was found. " +
        "Answer format: for any question about what the texts say, reply in exactly this shape, with no working notes before it. " +
        "A heading \"From the corpus\", then each quotation as its own block quote, the line word for word, followed by " +
        "its path and line number in parentheses, for example: (01_git_repos/ebible/corpus/eng-engDRA.txt, line 23759). " +
        "A place name or any other fact must itself be quoted with its line, or left out. Never put an uncited statement " +
        "under \"From the corpus\". Add a heading \"Beyond the corpus\" only if the user asked for outside knowledge, and " +
        "start every sentence in it with \"Not from the corpus:\". If the user did not ask, leave that section out, and " +
        "do not name a chapter and verse, or any other fact, that no corpus line shows. If nothing was found, reply: " +
        "\"From the corpus: nothing found. Searched for: <the wordings and spellings you tried>.\"";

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
