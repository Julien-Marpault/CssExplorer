using CssExplorer.Parsing;
using System.Collections.Generic;
using System.Linq;

namespace CssExplorer.Indexing;

internal sealed class CssCustomPropertyIndex
{
    private readonly List<CssCustomPropertyLocation> _declarations = [];

    public CssCustomPropertyIndex(IDictionary<string, string> fileContents)
    {
        foreach (KeyValuePair<string, string> entry in fileContents)
        {
            IReadOnlyList<CssCustomPropertyDeclaration> parsed = CssCustomPropertyParser.Parse(entry.Value);
            foreach (CssCustomPropertyDeclaration decl in parsed)
            {
                _declarations.Add(new CssCustomPropertyLocation(decl.Name, decl.Value, entry.Key, decl.Line, decl.Column));
            }
        }
    }

    private CssCustomPropertyIndex(List<CssCustomPropertyLocation> declarations)
    {
        _declarations = declarations;
    }

    public IReadOnlyList<CssCustomPropertyLocation> AllDeclarations => _declarations;

    public IReadOnlyList<CssCustomPropertyLocation> Lookup(string propertyName)
    {
        return [.. _declarations.Where(d => d.Name == propertyName)];
    }

    public bool HasProperty(string propertyName)
    {
        return _declarations.Any(d => d.Name == propertyName);
    }

    public CssCustomPropertyIndex WithFileOverlay(string filePath, string content)
    {
        List<CssCustomPropertyLocation> newDecls = [.. _declarations.Where(d => d.FilePath != filePath)];
        IReadOnlyList<CssCustomPropertyDeclaration> parsed = CssCustomPropertyParser.Parse(content);
        foreach (CssCustomPropertyDeclaration decl in parsed)
        {
            newDecls.Add(new CssCustomPropertyLocation(decl.Name, decl.Value, filePath, decl.Line, decl.Column));
        }
        return new CssCustomPropertyIndex(newDecls);
    }
}
