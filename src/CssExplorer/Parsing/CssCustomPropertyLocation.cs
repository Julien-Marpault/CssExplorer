namespace CssExplorer.Parsing;

internal sealed class CssCustomPropertyLocation(string name, string value, string filePath, int line, int column)
{
    public string Name { get; } = name;
    public string Value { get; } = value;
    public string FilePath { get; } = filePath;
    public int Line { get; } = line;
    public int Column { get; } = column;
}
