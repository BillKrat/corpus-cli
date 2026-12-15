using System.Globalization;

namespace CorpusCli.Cli.Commands;

/// <summary>Reads the value that follows an option, shared by the command parsers.</summary>
internal static class ArgumentReader
{
    public static bool TryValue(IReadOnlyList<string> args, ref int i, out string? value)
    {
        value = i + 1 < args.Count ? args[++i] : null;

        return value is not null;
    }

    public static bool TryNumber(IReadOnlyList<string> args, ref int i, out int number)
    {
        number = 0;

        return TryValue(args, ref i, out string? text)
            && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);
    }
}
