namespace CorpusCli.Presenters.ViewModels;

/// <summary>How a search ended. Views and hosts map this to their own signal (exit code, protocol error).</summary>
public enum SearchOutcome
{
    Success,
    InvalidRequest,
    NotFound,
    Unavailable,
}
