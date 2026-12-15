using CorpusCli.Cli.Commands;
using CorpusCli.Core.Messages;

namespace CorpusCli.Cli.Tests.Commands;

public class SearchArgumentParserTests
{
    [Fact]
    public void A_bare_query_uses_the_defaults()
    {
        SearchParseResult result = SearchArgumentParser.Parse(["per se notum"]);

        Assert.Equal(new SearchRequest("per se notum"), result.Request);
    }

    [Fact]
    public void Every_option_is_read()
    {
        SearchParseResult result = SearchArgumentParser.Parse(
            ["--regex", "--exact", "-s", "05_ccel", "-C", "3", "--max", "7", "--max-chars", "2500", "q"]);

        Assert.Equal(
            new SearchRequest("q", SearchKind.Regex, TextFolding.None, "05_ccel", 3, 7, 2500),
            result.Request);
    }

    [Fact]
    public void Everything_after_a_double_dash_is_the_query()
    {
        SearchParseResult result = SearchArgumentParser.Parse(["--", "-v"]);

        Assert.Equal("-v", result.Request!.Query);
    }

    [Theory]
    [InlineData]
    [InlineData("--exact")]
    [InlineData("a", "b")]
    [InlineData("--nope", "a")]
    [InlineData("q", "-C")]
    [InlineData("q", "-C", "x")]
    [InlineData("q", "-C", "-1")]
    [InlineData("q", "--max", "99999999999")]
    [InlineData("q", "--scope")]
    public void A_malformed_command_gives_a_message_and_no_request(params string[] args)
    {
        SearchParseResult result = SearchArgumentParser.Parse(args);

        Assert.Null(result.Request);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
    }
}
