namespace CorpusCli.Mcp.Views;

/// <summary>What one tool call answers with: the text the model reads, and whether it describes a failure.</summary>
public sealed record ToolReply(string Text, bool IsError);
