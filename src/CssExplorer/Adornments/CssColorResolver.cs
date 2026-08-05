using CssExplorer.Indexing;
using CssExplorer.Parsing;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Media;

namespace CssExplorer.Adornments;

internal static class CssColorResolver
{
    private static readonly Regex VarPattern = new(@"^var\(\s*(--[\w-]+)", RegexOptions.Compiled);

    public static Color? Resolve(string propertyName, CssCustomPropertyIndex index, int maxDepth = 10)
    {
        for (int i = 0; i < maxDepth; i++)
        {
            IReadOnlyList<CssCustomPropertyLocation> locations = index.Lookup(propertyName);
            if (locations.Count == 0)
                return null;

            string value = locations[0].Value.Trim();

            Match match = VarPattern.Match(value);
            if (match.Success)
            {
                propertyName = match.Groups[1].Value;
                continue;
            }

            if (CssColorParser.TryParse(value, out Color color))
                return color;

            return null;
        }

        return null;
    }
}
