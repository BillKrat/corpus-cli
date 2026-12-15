using CorpusCli.Presenters.Search;
using Microsoft.Extensions.DependencyInjection;

namespace CorpusCli.Presenters.DependencyInjection;

public static class PresentersServiceCollectionExtensions
{
    public static IServiceCollection AddCorpusPresenters(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<ISearchPresenter, SearchPresenter>();

        return services;
    }
}
