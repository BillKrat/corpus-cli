namespace CorpusCli.Dal.FileSystem.Options;

/// <summary>Settings for reading a corpus kept as a folder of text files.</summary>
public sealed class FileSystemCorpusOptions
{
    /// <summary>The corpus folder. Every path the tool reads is resolved under it. Normally from CORPUS_ROOT.</summary>
    public string? RootPath { get; set; }

    /// <summary>File extensions that count as corpus text. The extracted text layer is plain ".txt".</summary>
    public IList<string> Extensions { get; } = [".txt"];

    /// <summary>How many files are read at the same time; 0 or less means one per processor.</summary>
    public int MaxDegreeOfParallelism { get; set; }

    /// <summary>Longest stretch of one line returned; longer lines are cut around the match.</summary>
    public int MaxLineCharacters { get; set; } = 500;
}
