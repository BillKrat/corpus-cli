using ModelContextProtocol.Protocol;

namespace CorpusCli.Mcp.Server;

/// <summary>Runs the corpus tools as a Model Context Protocol server over a transport.</summary>
public interface ICorpusMcpServer
{
    /// <summary>Serves a client over standard input and output until the client disconnects or the token is cancelled. Standard output carries protocol messages only.</summary>
    Task RunStdioAsync(CancellationToken cancellationToken);

    /// <summary>Serves a client over the given transport until it closes or the token is cancelled.</summary>
    Task RunAsync(ITransport transport, CancellationToken cancellationToken);
}
