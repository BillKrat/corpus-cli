using CorpusCli.Cli.Commands;
using CorpusCli.Core.Messages;

namespace CorpusCli.Cli.Tests.Commands;

public class ListAndProvenanceArgumentParserTests
{
    [Fact]
    public void List_with_no_arguments_lists_the_root()
    {
        ListParseResult result = ListArgumentParser.Parse([]);

        Assert.Equal(new ListRequest(), result.Request);
    }

    [Fact]
    public void List_takes_a_path_and_limits()
    {
        ListParseResult result = ListArgumentParser.Parse(["05_ccel/some folder", "--max", "50", "--max-chars", "5000"]);

        Assert.Equal(new ListRequest("05_ccel/some folder", 50, 5000), result.Request);
    }

    [Theory]
    [InlineData("a", "b")]
    [InlineData("--max")]
    [InlineData("--max", "x")]
    [InlineData("--nope")]
    public void Bad_list_arguments_give_a_message_and_no_request(params string[] args)
    {
        ListParseResult result = ListArgumentParser.Parse(args);

        Assert.Null(result.Request);
        Assert.NotEmpty(result.Error!);
    }

    [Fact]
    public void Provenance_takes_one_path_and_honours_the_option_terminator()
    {
        Assert.Equal(new ProvenanceRequest("a b.txt"), ProvenanceArgumentParser.Parse(["a b.txt"]).Request);
        Assert.Equal(new ProvenanceRequest("-odd.txt"), ProvenanceArgumentParser.Parse(["--", "-odd.txt"]).Request);
    }

    [Theory]
    [InlineData]
    [InlineData("a.txt", "b.txt")]
    [InlineData("--nope")]
    public void Bad_provenance_arguments_give_a_message_and_no_request(params string[] args)
    {
        ProvenanceParseResult result = ProvenanceArgumentParser.Parse(args);

        Assert.Null(result.Request);
        Assert.NotEmpty(result.Error!);
    }
}
