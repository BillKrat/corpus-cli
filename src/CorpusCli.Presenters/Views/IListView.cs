using CorpusCli.Presenters.ViewModels;

namespace CorpusCli.Presenters.Views;

/// <summary>What the list presenter needs from a screen. Implemented by the console and, later, the MCP server.</summary>
public interface IListView
{
    void ShowResult(ListViewModel result);

    void ShowError(ErrorViewModel error);
}
