using System.Collections.Concurrent;
using CorpusCli.Core.Contracts;
using CorpusCli.Core.Entities;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;
using CorpusCli.Dal.FileSystem.Listing;
using CorpusCli.Dal.FileSystem.Options;
using CorpusCli.Dal.FileSystem.Read;
using CorpusCli.Dal.FileSystem.Security;
using CorpusCli.Dal.FileSystem.Sources;
using CorpusCli.Dal.FileSystem.Text;

namespace CorpusCli.Dal.FileSystem.Search;

/// <summary>
/// Searches a corpus kept as a folder of text files by reading every file in scope, in parallel.
/// No index: what is on disk is what is searched, so there is nothing to build or keep in sync.
/// </summary>
public sealed class FileSystemCorpusDal : ICorpusDal
{
    private static readonly EnumerationOptions EnumerationRules = new()
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint,
    };

    private readonly FileSystemCorpusOptions _options;
    private readonly CorpusSandbox _sandbox;

    public FileSystemCorpusDal(FileSystemCorpusOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _sandbox = new CorpusSandbox(options);
    }

    public Task<SearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        string root = _sandbox.Root;
        (string target, bool isFile) = _sandbox.ResolveScope(root, request.Scope);
        LineMatcher matcher = LineMatcher.Create(request);

        return Task.Run(() => ScanAll(root, target, isFile, matcher, request, cancellationToken), cancellationToken);
    }

    public Task<ReadResponse> ReadAsync(ReadRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        string root = _sandbox.Root;
        (string target, bool isFile) = ResolveDocument(root, request.Path);
        if (!isFile || !HasCorpusExtension(target))
        {
            throw new CorpusNotFoundException($"Document not found in the corpus: {request.Path}");
        }

        return Task.Run(() => ReadFile(root, target, request), cancellationToken);
    }

    public Task<ProvenanceResponse> ProvenanceAsync(ProvenanceRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        string root = _sandbox.Root;
        (string target, bool isFile) = ResolveDocument(root, request.Path);
        if (!isFile || !HasCorpusExtension(target))
        {
            throw new CorpusNotFoundException($"Document not found in the corpus: {request.Path}");
        }

        string relative = CorpusSandbox.ToRelative(root, target);
        var response = new ProvenanceResponse(relative, CorpusSandbox.CollectionOf(relative), SidecarReader.Find(root, target));

        return Task.FromResult(response);
    }

    public Task<ListResponse> ListAsync(ListRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        string root = _sandbox.Root;
        (string target, bool isFile) = request.Path is null ? (root, false) : ResolveFolder(root, request.Path);
        if (isFile)
        {
            throw new CorpusNotFoundException($"Folder not found in the corpus: {request.Path}");
        }

        return Task.Run(() => ListFolder(root, target, request), cancellationToken);
    }

    private ListResponse ListFolder(string root, string target, ListRequest request)
    {
        try
        {
            return FolderLister.List(root, target, request, _options.Extensions);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new CorpusUnavailableException($"The folder could not be read: {request.Path}");
        }
    }

    private (string FullPath, bool IsFile) ResolveFolder(string root, string path)
    {
        try
        {
            return _sandbox.ResolveScope(root, path);
        }
        catch (CorpusNotFoundException)
        {
            throw new CorpusNotFoundException($"Folder not found in the corpus: {path}");
        }
    }

    private (string FullPath, bool IsFile) ResolveDocument(string root, string path)
    {
        try
        {
            return _sandbox.ResolveScope(root, path);
        }
        catch (CorpusNotFoundException)
        {
            throw new CorpusNotFoundException($"Document not found in the corpus: {path}");
        }
    }

    private static ReadResponse ReadFile(string root, string target, ReadRequest request)
    {
        try
        {
            return DocumentReader.Read(target, CorpusSandbox.ToRelative(root, target), request);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new CorpusUnavailableException($"The document could not be read: {request.Path}");
        }
    }

    private SearchResponse ScanAll(
        string root,
        string target,
        bool isFile,
        LineMatcher matcher,
        SearchRequest request,
        CancellationToken cancellationToken)
    {
        var results = new ConcurrentBag<FileScanResult>();
        int scanned = 0;
        int skipped = 0;

        var parallel = new ParallelOptions
        {
            CancellationToken = cancellationToken,
            MaxDegreeOfParallelism = _options.MaxDegreeOfParallelism > 0 ? _options.MaxDegreeOfParallelism : Environment.ProcessorCount,
        };

        try
        {
            Parallel.ForEach(EnumerateFiles(target, isFile), parallel, file =>
            {
                try
                {
                    FileScanResult result = FileScanner.Scan(
                        file,
                        CorpusSandbox.ToRelative(root, file),
                        matcher,
                        request.ContextLines,
                        request.MaxMatches,
                        _options.MaxLineCharacters);

                    Interlocked.Increment(ref scanned);
                    if (result.MatchCount > 0)
                    {
                        results.Add(result);
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Interlocked.Increment(ref skipped);
                }
            });
        }
        catch (AggregateException ex) when (ex.InnerExceptions.Any(e => e is InvalidRequestException))
        {
            throw ex.InnerExceptions.First(e => e is InvalidRequestException);
        }

        if (scanned == 0 && skipped == 0)
        {
            // Nothing to search is a setup problem (wrong folder), not "the topic is not in the texts".
            string where = string.IsNullOrEmpty(request.Scope) ? "The corpus folder has" : $"The scope \"{request.Scope}\" has";
            throw new CorpusUnavailableException(
                where + " no .txt files in it, so nothing was searched. Only .txt files are searched: other kinds " +
                "(.md, .html, .pdf, .docx) are skipped. Choose the folder that holds your .txt files.");
        }

        return Merge(results, scanned, skipped, request.MaxMatches);
    }

    private IEnumerable<string> EnumerateFiles(string target, bool isFile)
    {
        if (isFile)
        {
            return HasCorpusExtension(target) ? [target] : [];
        }

        return Directory.EnumerateFiles(target, "*", EnumerationRules).Where(HasCorpusExtension);
    }

    private bool HasCorpusExtension(string path) =>
        _options.Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    // Files finish in any order, so sort by path to make the answer the same on every run.
    private static SearchResponse Merge(IEnumerable<FileScanResult> results, int scanned, int skipped, int maxMatches)
    {
        FileScanResult[] ordered = results.OrderBy(r => r.RelativePath, StringComparer.Ordinal).ToArray();

        var hits = new List<SearchHit>(Math.Min(maxMatches, 64));
        int total = 0;

        foreach (FileScanResult file in ordered)
        {
            total += file.MatchCount;
            foreach (SearchHit hit in file.Hits)
            {
                if (hits.Count < maxMatches)
                {
                    hits.Add(hit);
                }
            }
        }

        return new SearchResponse(hits, total, ordered.Length, scanned, skipped, Truncated: total > hits.Count);
    }
}
