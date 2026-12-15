using CorpusCli.Bll.Corpus;
using CorpusCli.Core.Contracts;
using CorpusCli.Core.Entities;
using CorpusCli.Core.Exceptions;
using CorpusCli.Core.Messages;

namespace CorpusCli.Bll.Tests.Corpus;

public class CorpusBllReadTests
{
    private sealed class FakeDal : ICorpusDal
    {
        private readonly ReadResponse _response;

        public FakeDal(ReadResponse response) => _response = response;

        public int Calls { get; private set; }

        public Task<SearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ReadResponse> ReadAsync(ReadRequest request, CancellationToken cancellationToken)
        {
            Calls++;

            return Task.FromResult(_response);
        }

        public Task<ProvenanceResponse> ProvenanceAsync(ProvenanceRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ListResponse> ListAsync(ListRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private static ReadResponse Answer(int start, int total, params string[] lines) =>
        new(new Citation("a.txt", string.Empty, start, start + lines.Length - 1), lines, total, false);

    [Fact]
    public async Task A_valid_request_goes_to_the_data_layer_and_its_answer_comes_back()
    {
        var dal = new FakeDal(Answer(1, 3, "a", "b"));

        ReadResponse response = await new CorpusBll(dal).ReadAsync(new ReadRequest("a.txt"), CancellationToken.None);

        Assert.Equal(1, dal.Calls);
        Assert.Equal(["a", "b"], response.Lines);
        Assert.False(response.Truncated);
    }

    public static TheoryData<ReadRequest> BadRequests() => new()
    {
        new ReadRequest(""),
        new ReadRequest("   "),
        new ReadRequest("../x.txt"),
        new ReadRequest("a/../x.txt"),
        new ReadRequest("/etc/passwd"),
        new ReadRequest("C:\\x.txt"),
        new ReadRequest("a\nb.txt"),
        new ReadRequest(new string('a', 501)),
        new ReadRequest("a.txt", StartLine: 0),
        new ReadRequest("a.txt", LineCount: 0),
        new ReadRequest("a.txt", LineCount: 501),
        new ReadRequest("a.txt", MaxCharacters: 999),
        new ReadRequest("a.txt", MaxCharacters: 100_001),
    };

    [Theory]
    [MemberData(nameof(BadRequests))]
    public async Task A_bad_request_is_rejected_before_the_data_layer_is_called(ReadRequest request)
    {
        var dal = new FakeDal(Answer(1, 1, "a"));

        await Assert.ThrowsAsync<InvalidRequestException>(() => new CorpusBll(dal).ReadAsync(request, CancellationToken.None));

        Assert.Equal(0, dal.Calls);
    }

    [Fact]
    public async Task A_start_past_the_end_is_rejected_with_the_line_count()
    {
        var dal = new FakeDal(Answer(9, 4));

        InvalidRequestException error = await Assert.ThrowsAsync<InvalidRequestException>(
            () => new CorpusBll(dal).ReadAsync(new ReadRequest("a.txt", StartLine: 9), CancellationToken.None));

        Assert.Contains("4 lines", error.Message);
    }

    [Fact]
    public async Task Lines_beyond_the_character_budget_are_dropped_and_the_citation_follows()
    {
        string line = new('x', 400);
        var dal = new FakeDal(Answer(10, 50, line, line, line, line));

        ReadResponse response = await new CorpusBll(dal).ReadAsync(new ReadRequest("a.txt", StartLine: 10, MaxCharacters: 1_000), CancellationToken.None);

        Assert.Equal(2, response.Lines.Count);
        Assert.True(response.Truncated);
        Assert.Equal(new Citation("a.txt", string.Empty, 10, 11), response.Citation);
    }

    [Fact]
    public async Task A_first_line_over_the_budget_is_cut_rather_than_dropped()
    {
        var dal = new FakeDal(Answer(1, 1, new string('x', 5_000)));

        ReadResponse response = await new CorpusBll(dal).ReadAsync(new ReadRequest("a.txt", MaxCharacters: 1_000), CancellationToken.None);

        string kept = Assert.Single(response.Lines);
        Assert.Equal(1_001, kept.Length);
        Assert.True(response.Truncated);
    }
}
