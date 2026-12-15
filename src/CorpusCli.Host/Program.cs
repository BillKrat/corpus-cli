using CorpusCli.Bll.DependencyInjection;
using CorpusCli.Cli.Commands;
using CorpusCli.Cli.DependencyInjection;
using CorpusCli.Dal.FileSystem.DependencyInjection;
using CorpusCli.Presenters.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services
    .AddFileSystemCorpusDal(options => options.RootPath = Environment.GetEnvironmentVariable("CORPUS_ROOT"))
    .AddCorpusBll()
    .AddCorpusPresenters()
    .AddCorpusCli();

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

try
{
    await using ServiceProvider provider = services.BuildServiceProvider();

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
