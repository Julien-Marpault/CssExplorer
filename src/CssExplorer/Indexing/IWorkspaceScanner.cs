using System.Collections.Generic;

namespace CssExplorer.Indexing;

internal interface IWorkspaceScanner
{
    IDictionary<string, string> ScanCssFiles();
    string? GetSolutionDirectory();
}
