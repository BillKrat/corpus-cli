using System.Globalization;
using System.Text;

namespace CorpusCli.Dal.FileSystem.Text;

/// <summary>
/// Folds text so spelling variants compare equal: case, accents, ligatures, the long s and the final sigma.
/// Only used to decide whether a line matches; the text returned to the user is never folded.
/// </summary>
internal static class TextFolder
{
    // One folded form per UTF-16 unit, filled on first use. Racing writers store the same immutable string.
    private static readonly string?[] Cache = new string?[char.MaxValue + 1];

    /// <summary>
    /// Folds <paramref name="text"/>. When <paramref name="buildMap"/> is true and the length changes,
    /// <paramref name="map"/> holds, for each folded character, the index of the original character it came from.
    /// A null map means the two strings line up one to one.
    /// </summary>
    public static string Fold(string text, bool buildMap, out int[]? map)
    {
        map = null;

        if (Ascii.IsValid(text))
        {
            return text.ToLowerInvariant();
        }

        var folded = new StringBuilder(text.Length);
        List<int>? indexes = buildMap ? new List<int>(text.Length) : null;

        for (int i = 0; i < text.Length; i++)
        {
            string piece = FoldChar(text[i]);
            folded.Append(piece);

            if (indexes is not null)
            {
                for (int k = 0; k < piece.Length; k++)
                {
                    indexes.Add(i);
                }
            }
        }

        map = indexes?.ToArray();

        return folded.ToString();
    }

    public static string Fold(string text) => Fold(text, buildMap: false, out _);

    private static string FoldChar(char c)
    {
        if (c < 0x80)
        {
            return char.ToLowerInvariant(c).ToString();
        }

        string? cached = Cache[c];
        if (cached is not null)
        {
            return cached;
        }

        string computed = Compute(c);
        Cache[c] = computed;

        return computed;
    }

    private static string Compute(char c)
    {
        if (char.IsSurrogate(c))
        {
            return c.ToString();
        }

        if (char.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
        {
            return string.Empty;
        }

        var result = new StringBuilder(4);
        foreach (char d in c.ToString().Normalize(NormalizationForm.FormD))
        {
            if (char.GetUnicodeCategory(d) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            result.Append(Plain(char.ToLowerInvariant(d)));
        }

        return result.ToString();
    }

    private static string Plain(char c) => c switch
    {
        'æ' or 'ǽ' or 'ǣ' => "ae",
        'œ' => "oe",
        'ß' => "ss",
        'ſ' => "s",
        'ς' => "σ",
        _ => c.ToString(),
    };
}
