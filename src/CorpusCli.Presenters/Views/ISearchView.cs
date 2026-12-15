using CorpusCli.Presenters.ViewModels;

namespace CorpusCli.Presenters.Views;

/// <summary>What the search presenter needs from a screen. Implemented by the console and, later, the MCP server.</summary>
public interface ISearchView
{
    void ShowResult(SearchViewModel result);

    void ShowError(ErrorViewModel error);
}
