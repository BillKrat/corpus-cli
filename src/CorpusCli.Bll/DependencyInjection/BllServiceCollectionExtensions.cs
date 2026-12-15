using CorpusCli.Bll.Corpus;
using CorpusCli.Core.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace CorpusCli.Bll.DependencyInjection;

public static class BllServiceCollectionExtensions
{
    /// <summary>Registers the business layer. It needs an <see cref="ICorpusDal"/> registered by a data project.</summary>
    public static IServiceCollection AddCorpusBll(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<ICorpusBll, CorpusBll>();

        return services;
    }
}
