using CorpusCli.Cli.Commands;
using CorpusCli.Core.Messages;

namespace CorpusCli.Cli.Tests.Commands;

public class ReadArgumentParserTests
{
    [Fact]
    public void A_path_alone_gives_the_default_range()
    {
        ReadParseResult result = ReadArgumentParser.Parse(["05_ccel/summa.txt"]);

        Assert.Equal(new ReadRequest("05_ccel/summa.txt"), result.Request);
    }

    [Fact]
    public void Options_set_the_range_and_the_budget()
    {
        ReadParseResult result = ReadArgumentParser.Parse(["a b.txt", "-n", "40", "--lines", "25", "--max-chars", "5000"]);

        Assert.Equal(new ReadRequest("a b.txt", 40, 25, 5000), result.Request);
    }

    [Fact]
    public void A_path_that_starts_with_a_dash_is_taken_after_the_option_terminator()
    {
        ReadParseResult result = ReadArgumentParser.Parse(["--", "-odd.txt"]);

        Assert.Equal("-odd.txt", result.Request!.Path);
    }

    [Theory]
    [InlineData]
    [InlineData("a.txt", "b.txt")]
    [InlineData("a.txt", "--start")]
    [InlineData("a.txt", "--start", "x")]
    [InlineData("a.txt", "--start", "-5")]
    [InlineData("a.txt", "--nope")]
    public void Bad_arguments_give_a_message_and_no_request(params string[] args)
    {
        ReadParseResult result = ReadArgumentParser.Parse(args);

        Assert.Null(result.Request);
        Assert.NotEmpty(result.Error!);
    }
}
