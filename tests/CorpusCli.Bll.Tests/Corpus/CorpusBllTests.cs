using CorpusCli.Bll.Corpus;
using CorpusCli.Core.Contracts;
using CorpusCli.Core.Entities;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;

namespace CorpusCli.Bll.Tests.Corpus;

public class CorpusBllTests
{
    private sealed class FakeDal : ICorpusDal
    {
        private readonly SearchResponse _response;

        public FakeDal(SearchResponse response) => _response = response;

        public int Calls { get; private set; }

        public Task<SearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken)
        {
            Calls++;

            return Task.FromResult(_response);
        }

        public Task<ReadResponse> ReadAsync(ReadRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ProvenanceResponse> ProvenanceAsync(ProvenanceRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ListResponse> ListAsync(ListRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private static SearchHit Hit(int line, int size = 100) =>
        new(new Citation("a.txt", string.Empty, line, line), line, new string('x', size), [], []);

    private static SearchResponse Response(params SearchHit[] hits) =>
        new(hits, hits.Length, 1, 1, 0, false);

    [Fact]
    public async Task A_valid_request_goes_to_the_data_layer_and_its_answer_comes_back()
    {
        var dal = new FakeDal(Response(Hit(1), Hit(2)));

        SearchResponse response = await new CorpusBll(dal).SearchAsync(new SearchRequest("x"), CancellationToken.None);

        Assert.Equal(1, dal.Calls);
        Assert.Equal(2, response.Hits.Count);
        Assert.False(response.Truncated);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task An_empty_query_is_rejected_before_the_data_layer_is_called(string query)
    {
        var dal = new FakeDal(Response());

        await Assert.ThrowsAsync<InvalidRequestException>(
            () => new CorpusBll(dal).SearchAsync(new SearchRequest(query), CancellationToken.None));

        Assert.Equal(0, dal.Calls);
    }

    public static TheoryData<SearchRequest> BadRequests() => new()
    {
        new SearchRequest(new string('a', 1_001)),
        new SearchRequest("x", Kind: SearchKind.Regex) with { Query = "(" },
        new SearchRequest("x", ContextLines: -1),
        new SearchRequest("x", ContextLines: 11),
        new SearchRequest("x", MaxMatches: 0),
        new SearchRequest("x", MaxMatches: 201),
        new SearchRequest("x", MaxCharacters: 999),
        new SearchRequest("x", MaxCharacters: 100_001),
        new SearchRequest("x", Scope: string.Empty),
        new SearchRequest("x", Scope: "../x"),
        new SearchRequest("x", Scope: "a/../x"),
        new SearchRequest("x", Scope: "a\\..\\x"),
        new SearchRequest("x", Scope: "/etc"),
        new SearchRequest("x", Scope: "\\share"),
        new SearchRequest("x", Scope: "C:\\x"),
        new SearchRequest("x", Scope: "a\nb"),
        new SearchRequest("x", Scope: new string('a', 501)),
    };

    [Theory]
    [MemberData(nameof(BadRequests))]
    public async Task Requests_outside_the_limits_are_rejected_before_the_data_layer_is_called(SearchRequest request)
    {
        var dal = new FakeDal(Response());

        await Assert.ThrowsAsync<InvalidRequestException>(
            () => new CorpusBll(dal).SearchAsync(request, CancellationToken.None));

        Assert.Equal(0, dal.Calls);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(10, 200)]
    public async Task Limits_are_inclusive_at_their_edges(int context, int max)
    {
        var dal = new FakeDal(Response());

        await new CorpusBll(dal).SearchAsync(new SearchRequest("x", ContextLines: context, MaxMatches: max, MaxCharacters: 1_000), CancellationToken.None);

        Assert.Equal(1, dal.Calls);
    }

    [Fact]
    public async Task The_character_budget_trims_hits_and_says_so()
    {
        var dal = new FakeDal(new SearchResponse([Hit(1, 600), Hit(2, 600), Hit(3, 600)], 3, 1, 1, 0, Truncated: false));

        SearchResponse response = await new CorpusBll(dal).SearchAsync(new SearchRequest("x", MaxCharacters: 1_000), CancellationToken.None);

        Assert.Single(response.Hits);
        Assert.True(response.Truncated);
        Assert.Equal(3, response.TotalMatches);
    }

    [Fact]
    public async Task The_first_hit_is_kept_even_when_it_alone_is_over_budget()
    {
        var dal = new FakeDal(Response(Hit(1, 5_000)));

        SearchResponse response = await new CorpusBll(dal).SearchAsync(new SearchRequest("x", MaxCharacters: 1_000), CancellationToken.None);

        Assert.Single(response.Hits);
        Assert.False(response.Truncated);
    }

    [Fact]
    public async Task A_truncation_reported_by_the_data_layer_is_kept()
    {
        var dal = new FakeDal(new SearchResponse([Hit(1)], 9, 1, 1, 0, Truncated: true));

        SearchResponse response = await new CorpusBll(dal).SearchAsync(new SearchRequest("x"), CancellationToken.None);

        Assert.True(response.Truncated);
    }

    [Fact]
    public async Task A_missing_data_layer_or_request_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => new CorpusBll(null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => new CorpusBll(new FakeDal(Response())).SearchAsync(null!, CancellationToken.None));
    }
}
