using System.Text;

namespace CorpusCli.Presenters.Views;

/// <summary>
/// Makes corpus text safe to show in any view: control characters (including terminal escape sequences and the
/// newlines and tabs found in a few file names) become visible escapes, so one record stays on one line.
/// </summary>
public static class ViewText
{
    public static string Escape(string text, bool keepTabs)
    {
        ArgumentNullException.ThrowIfNull(text);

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
