namespace CssExplorer.Parsing;

internal sealed class CssCustomPropertyDeclaration(string name, string value, int line, int column)
{
    public string Name { get; } = name;
    public string Value { get; } = value;
    public int Line { get; } = line;
    public int Column { get; } = column;
}
