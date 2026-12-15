using CorpusCli.Mcp.Views;
using ModelContextProtocol.Protocol;

namespace CorpusCli.Mcp.Tools;

internal static class ToolResults
{
    public static CallToolResult From(ToolReply? reply) =>
        new()
        {
            Content = [new TextContentBlock { Text = reply?.Text ?? "Error: the tool produced no result." }],
            IsError = reply is null || reply.IsError,
        };
}
