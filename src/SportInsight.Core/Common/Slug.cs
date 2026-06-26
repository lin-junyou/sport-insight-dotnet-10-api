using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace SportInsight.Core.Common;

public static partial class Slug
{
    public static string Generate(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return Guid.NewGuid().ToString("n")[..8];

        var normalized = input.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var ch in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        }

        var slug = sb.ToString().Normalize(NormalizationForm.FormC);
        // Keep ascii letters/digits and CJK; turn everything else into hyphens.
        slug = NonSlugChars().Replace(slug, "-");
        slug = MultiHyphen().Replace(slug, "-").Trim('-');

        return string.IsNullOrEmpty(slug) ? Guid.NewGuid().ToString("n")[..8] : slug;
    }

    [GeneratedRegex(@"[^a-z0-9一-鿿]+")]
    private static partial Regex NonSlugChars();

    [GeneratedRegex("-{2,}")]
    private static partial Regex MultiHyphen();
}
