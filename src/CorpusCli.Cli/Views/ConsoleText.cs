using System.Text;

namespace CorpusCli.Cli.Views;

/// <summary>Makes corpus text safe to print: control characters (including escape sequences) are shown as visible escapes.</summary>
internal static class ConsoleText
{
    public static string Escape(string text, bool keepTabs)
    {
        if (!text.Any(c => char.IsControl(c) && !(keepTabs && c == '\t')))
        {
            return text;
        }

        var builder = new StringBuilder(text.Length + 8);
        foreach (char c in text)
        {
            if (!char.IsControl(c) || (keepTabs && c == '\t'))
            {
                builder.Append(c);
                continue;
            }

            builder.Append(c switch
            {
                '\n' => "\\n",
                '\r' => "\\r",
                '\t' => "\\t",
                _ => $"\\u{(int)c:x4}",
            });
        }

        return builder.ToString();
    }
}
