using CorpusCli.Mcp.Server;
using CorpusCli.Mcp.Tools;
using CorpusCli.Presenters.Listing;
using CorpusCli.Presenters.Read;
using CorpusCli.Presenters.Search;
using CorpusCli.Presenters.Sources;
using Microsoft.Extensions.DependencyInjection;

namespace CorpusCli.Mcp.DependencyInjection;

public static class McpServiceCollectionExtensions
{
    /// <summary>Registers the MCP tools and the server that exposes them. Needs the presenters registered.</summary>
    public static IServiceCollection AddCorpusMcp(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton(provider => new SearchTool(provider.GetRequiredService<ISearchPresenter>()));
        services.AddSingleton(provider => new ReadTool(provider.GetRequiredService<IReadPresenter>()));
        services.AddSingleton(provider => new ListTool(provider.GetRequiredService<IListPresenter>()));
        services.AddSingleton(provider => new ProvenanceTool(provider.GetRequiredService<IProvenancePresenter>()));
        services.AddSingleton<ICorpusMcpServer>(provider => new CorpusMcpServer(
            provider.GetRequiredService<SearchTool>(),
            provider.GetRequiredService<ReadTool>(),
            provider.GetRequiredService<ListTool>(),
            provider.GetRequiredService<ProvenanceTool>()));

        return services;
    }
}
