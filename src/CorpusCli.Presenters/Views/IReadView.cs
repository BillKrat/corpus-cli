using CorpusCli.Presenters.ViewModels;

namespace CorpusCli.Presenters.Views;

/// <summary>What the read presenter needs from a screen. Implemented by the console and, later, the MCP server.</summary>
public interface IReadView
{
    void ShowResult(ReadViewModel result);

    void ShowError(ErrorViewModel error);
}
