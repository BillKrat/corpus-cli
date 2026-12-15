using CorpusCli.Bll.Corpus;
using CorpusCli.Core.Contracts;
using CorpusCli.Core.Entities;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;

namespace CorpusCli.Bll.Tests.Corpus;

public class CorpusBllListAndProvenanceTests
{
    private sealed class FakeDal : ICorpusDal
    {
        public int Calls { get; private set; }

        public ListResponse? ListAnswer { get; init; }

        public ProvenanceResponse? ProvenanceAnswer { get; init; }

        public Task<SearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ReadResponse> ReadAsync(ReadRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ProvenanceResponse> ProvenanceAsync(ProvenanceRequest request, CancellationToken cancellationToken)
        {
            Calls++;

            return Task.FromResult(ProvenanceAnswer!);
        }

        public Task<ListResponse> ListAsync(ListRequest request, CancellationToken cancellationToken)
        {
            Calls++;

            return Task.FromResult(ListAnswer!);
        }
    }

    private static CorpusEntry Entry(string path) => new(path, path, IsFolder: false, SizeBytes: 1);

    public static TheoryData<ListRequest> BadListRequests() => new()
    {
        new ListRequest(string.Empty),
        new ListRequest("../x"),
        new ListRequest("/abs"),
        new ListRequest("C:\\x"),
        new ListRequest(MaxEntries: 0),
        new ListRequest(MaxEntries: 501),
        new ListRequest(MaxCharacters: 999),
        new ListRequest(MaxCharacters: 100_001),
    };

    [Theory]
    [MemberData(nameof(BadListRequests))]
    public async Task A_bad_list_request_is_rejected_before_the_data_layer_is_called(ListRequest request)
    {
        var dal = new FakeDal();

        await Assert.ThrowsAsync<InvalidRequestException>(() => new CorpusBll(dal).ListAsync(request, CancellationToken.None));

        Assert.Equal(0, dal.Calls);
    }

    [Fact]
    public async Task A_valid_list_request_returns_the_data_layers_answer()
    {
        var dal = new FakeDal { ListAnswer = new ListResponse("c", [Entry("c/a.txt")], 1, false) };

        ListResponse response = await new CorpusBll(dal).ListAsync(new ListRequest("c"), CancellationToken.None);

        Assert.Equal(1, dal.Calls);
        Assert.Single(response.Entries);
        Assert.False(response.Truncated);
    }

    [Fact]
    public async Task Entries_beyond_the_character_budget_are_dropped_and_the_list_says_so()
    {
        string name = new string('n', 400);
        var dal = new FakeDal { ListAnswer = new ListResponse(string.Empty, [Entry(name), Entry(name), Entry(name), Entry(name)], 4, false) };

        ListResponse response = await new CorpusBll(dal).ListAsync(new ListRequest(MaxCharacters: 1_000), CancellationToken.None);

        Assert.Equal(2, response.Entries.Count);
        Assert.True(response.Truncated);
        Assert.Equal(4, response.TotalEntries);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("../x.txt")]
    [InlineData("a/../x.txt")]
    [InlineData("/etc/passwd")]
    [InlineData("C:\\x.txt")]
    public async Task A_bad_provenance_path_is_rejected_before_the_data_layer_is_called(string path)
    {
        var dal = new FakeDal();

        await Assert.ThrowsAsync<InvalidRequestException>(() => new CorpusBll(dal).ProvenanceAsync(new ProvenanceRequest(path), CancellationToken.None));

        Assert.Equal(0, dal.Calls);
    }

    [Fact]
    public async Task Provenance_comes_back_exactly_as_the_data_layer_found_it_including_unknown()
    {
        var dal = new FakeDal { ProvenanceAnswer = new ProvenanceResponse("a.txt", string.Empty, null) };

        ProvenanceResponse response = await new CorpusBll(dal).ProvenanceAsync(new ProvenanceRequest("a.txt"), CancellationToken.None);

        Assert.Null(response.Provenance);
    }
}
