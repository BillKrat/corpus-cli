using CorpusCli.Presenters.ViewModels;
using CorpusCli.Presenters.Views;

namespace CorpusCli.Mcp.Views;

/// <summary>Turns a failure into the reply a model reads: a short, safe message and the error flag.</summary>
internal static class McpErrorText
{
    public static ToolReply Reply(ErrorViewModel error) =>
        new("Error: " + ViewText.Escape(error.Message, keepTabs: false), IsError: true);
}
