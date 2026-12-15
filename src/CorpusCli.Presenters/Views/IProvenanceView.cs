using CorpusCli.Presenters.ViewModels;

namespace CorpusCli.Presenters.Views;

/// <summary>What the provenance presenter needs from a screen. Implemented by the console and, later, the MCP server.</summary>
public interface IProvenanceView
{
    void ShowResult(ProvenanceViewModel result);

    void ShowError(ErrorViewModel error);
}
