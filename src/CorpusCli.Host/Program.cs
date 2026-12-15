using CorpusCli.Bll.DependencyInjection;
using CorpusCli.Cli.Commands;
using CorpusCli.Cli.DependencyInjection;
using CorpusCli.Dal.FileSystem.DependencyInjection;
using CorpusCli.Mcp.DependencyInjection;
using CorpusCli.Mcp.Server;
using CorpusCli.Presenters.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services
    .AddFileSystemCorpusDal(options => options.RootPath = Environment.GetEnvironmentVariable("CORPUS_ROOT"))
    .AddCorpusBll()
    .AddCorpusPresenters()
    .AddCorpusCli()
    .AddCorpusMcp();

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

try
{
    await using ServiceProvider provider = services.BuildServiceProvider();

    if (args.Length > 0 && args[0] == "mcp")
    {
        if (args.Length > 1)
        {
            Console.Error.WriteLine("corpus: \"mcp\" takes no arguments.");

            return 2;
        }

        // Standard output is the protocol channel from here on; only standard error may carry a message.
        Console.Error.WriteLine("corpus: MCP server ready on standard input and output.");
        await provider.GetRequiredService<ICorpusMcpServer>().RunStdioAsync(cancellation.Token);

        return 0;
    }

    return await provider.GetRequiredService<ICliApplication>().RunAsync(args, cancellation.Token);
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("corpus: cancelled.");

    return 130;
}
catch (Exception)
{
    // Details are deliberately not printed: nothing internal reaches the user (R12).
    Console.Error.WriteLine("corpus: an unexpected error occurred.");

    return 1;
}
