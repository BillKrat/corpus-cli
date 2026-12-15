using CorpusCli.Dal.FileSystem.Options;
using CorpusCli.Dal.FileSystem.Search;

namespace CorpusCli.Dal.FileSystem.Tests.Support;

/// <summary>A throwaway corpus folder for one test.</summary>
internal sealed class TempCorpus : IDisposable
{
    public TempCorpus()
    {
        Root = Path.Combine(Path.GetTempPath(), "corpuscli-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    public string Add(string relativePath, params string[] lines)
    {
        string full = Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, string.Join('\n', lines));

        return full;
    }

    public FileSystemCorpusDal CreateDal(Action<FileSystemCorpusOptions>? configure = null)
    {
        var options = new FileSystemCorpusOptions { RootPath = Root };
        configure?.Invoke(options);

        return new FileSystemCorpusDal(options);
    }

    public void Dispose()
    {
        if (Directory.Exists(Root))
        {
            Directory.Delete(Root, recursive: true);
        }
    }
}
