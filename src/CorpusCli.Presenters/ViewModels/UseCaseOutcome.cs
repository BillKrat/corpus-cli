namespace CorpusCli.Presenters.ViewModels;

/// <summary>How a use case (search, read) ended. Views and hosts map this to their own signal (exit code, protocol error).</summary>
public enum UseCaseOutcome
{
    Success,
    InvalidRequest,
    NotFound,
    Unavailable,
}
