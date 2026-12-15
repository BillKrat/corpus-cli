using CorpusCli.Presenters.Listing;
using CorpusCli.Presenters.Read;
using CorpusCli.Presenters.Search;
using CorpusCli.Presenters.Sources;
using Microsoft.Extensions.DependencyInjection;

namespace CorpusCli.Presenters.DependencyInjection;

public static class PresentersServiceCollectionExtensions
{
    public static IServiceCollection AddCorpusPresenters(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<ISearchPresenter, SearchPresenter>();
        services.AddSingleton<IReadPresenter, ReadPresenter>();
        services.AddSingleton<IListPresenter, ListPresenter>();
        services.AddSingleton<IProvenancePresenter, ProvenancePresenter>();

        return services;
    }
}
