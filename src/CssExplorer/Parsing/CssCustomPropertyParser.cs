using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace CssExplorer.Parsing;

internal static class CssCustomPropertyParser
{
    private static readonly Regex DeclarationPattern = new(
        @"(--[\w-]+)\s*:\s*([^;}\n]+)",
        RegexOptions.Compiled);

    public static IReadOnlyList<CssCustomPropertyDeclaration> Parse(string css)
    {
        List<CssCustomPropertyDeclaration> results = [];
        MatchCollection matches = DeclarationPattern.Matches(css);

        foreach (Match match in matches)
        {
            Group nameGroup = match.Groups[1];
            string value = match.Groups[2].Value.Trim();
            int line = CountNewlinesBefore(css, nameGroup.Index);
            int lineStart = css.LastIndexOf('\n', nameGroup.Index) + 1;
            int column = nameGroup.Index - lineStart;
            results.Add(new CssCustomPropertyDeclaration(nameGroup.Value, value, line, column));
        }

        return results;
    }

    private static int CountNewlinesBefore(string text, int index)
    {
        int count = 0;
        for (int i = 0; i < index; i++)
        {
            if (text[i] == '\n')
                count++;
        }
        return count;
    }
}
