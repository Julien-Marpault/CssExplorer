using CssExplorer.Indexing;
using CssExplorer.Parsing;
using System.Collections.Generic;

namespace CssExplorer.Navigation;

internal sealed class CssGoToDefinitionHandler(CssCustomPropertyIndex index, INavigationService navigation)
{
    private readonly CssCustomPropertyIndex _index = index;
    private readonly INavigationService _navigation = navigation;

    public bool Execute(string documentText, int cursorPosition, string? currentFilePath = null)
    {
        string? propertyName = CssVariableReferenceLocator.Locate(documentText, cursorPosition);

        if (propertyName is null)
            return false;

        IReadOnlyList<CssCustomPropertyLocation> declarations = _index.Lookup(propertyName);

        if (declarations.Count == 0)
            return false;

        CssCustomPropertyLocation target = declarations[0];

        if (currentFilePath != null)
        {
            CssCustomPropertyLocation? sameFile = null;
            foreach (CssCustomPropertyLocation decl in declarations)
            {
                if (string.Equals(decl.FilePath, currentFilePath, System.StringComparison.OrdinalIgnoreCase))
                {
                    sameFile = decl;
                    break;
                }
            }

            if (sameFile != null)
                target = sameFile;
        }

        _navigation.NavigateTo(target.FilePath, target.Line, target.Column);
        return true;
    }
}
