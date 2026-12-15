namespace CorpusCli.Cli.Commands;

/// <summary>The command-line application: routes arguments to a command and returns the process exit code.</summary>
public interface ICliApplication
{
    Task<int> RunAsync(IReadOnlyList<string> args, CancellationToken cancellationToken);
}
