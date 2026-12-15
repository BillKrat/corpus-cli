using CorpusCli.Cli.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace CorpusCli.Cli.DependencyInjection;

public static class CliServiceCollectionExtensions
{
    /// <summary>Registers the command-line application, writing to the process's standard streams.</summary>
    public static IServiceCollection AddCorpusCli(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<ICliApplication>(provider =>
            new CliApplication(
                provider.GetRequiredService<Presenters.Search.ISearchPresenter>(),
                provider.GetRequiredService<Presenters.Read.IReadPresenter>(),
                provider.GetRequiredService<Presenters.Listing.IListPresenter>(),
                provider.GetRequiredService<Presenters.Sources.IProvenancePresenter>(),
                Console.Out,
                Console.Error));

        return services;
    }
}
