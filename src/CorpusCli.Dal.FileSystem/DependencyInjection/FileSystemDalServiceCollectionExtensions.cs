using CorpusCli.Core.Contracts;
using CorpusCli.Dal.FileSystem.Options;
using CorpusCli.Dal.FileSystem.Search;
using Microsoft.Extensions.DependencyInjection;

namespace CorpusCli.Dal.FileSystem.DependencyInjection;

public static class FileSystemDalServiceCollectionExtensions
{
    /// <summary>Registers the folder-of-files data layer as the corpus data source.</summary>
    public static IServiceCollection AddFileSystemCorpusDal(this IServiceCollection services, Action<FileSystemCorpusOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        var options = new FileSystemCorpusOptions();
        configure(options);

        services.AddSingleton(options);
        services.AddSingleton<ICorpusDal, FileSystemCorpusDal>();

        return services;
    }
}
