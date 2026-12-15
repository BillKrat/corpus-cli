using System.Collections.Concurrent;
using CorpusCli.Core.Contracts;
using CorpusCli.Core.Entities;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;
using CorpusCli.Dal.FileSystem.Options;
using CorpusCli.Dal.FileSystem.Security;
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
