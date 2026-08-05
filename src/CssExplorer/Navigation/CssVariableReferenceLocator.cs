using System.Text.RegularExpressions;

namespace CssExplorer.Navigation;

internal static class CssVariableReferenceLocator
{
    private static readonly Regex VarPattern = new(
        @"var\(\s*(--[\w-]+)",
        RegexOptions.Compiled);

    public static string? Locate(string text, int cursorPosition)
    {
        MatchCollection matches = VarPattern.Matches(text);

        foreach (Match match in matches)
        {
            Group nameGroup = match.Groups[1];
            if (cursorPosition >= match.Index && cursorPosition < match.Index + match.Length)
            {
                return nameGroup.Value;
            }
        }

        return null;
    }
}
