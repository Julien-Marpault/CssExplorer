using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.IO;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;

namespace CssExplorer.Indexing;

[Export(typeof(IWorkspaceScanner))]
internal sealed class SolutionWorkspaceScanner : IWorkspaceScanner
{
    private static readonly string[] Extensions = ["*.css", "*.scss", "*.less"];

    public IDictionary<string, string> ScanCssFiles()
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        string? solutionDir = GetSolutionDirectory();
        if (solutionDir is null)
            return new Dictionary<string, string>();

        return ScanDirectory(solutionDir);
    }

    public string? GetSolutionDirectory()
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        IVsSolution solution = (IVsSolution)Package.GetGlobalService(typeof(SVsSolution));
        if (solution == null)
            return null;

        solution.GetSolutionInfo(out string solutionDir, out _, out _);
        return solutionDir;
    }

    internal static IDictionary<string, string> ScanDirectory(string directory)
    {
        Dictionary<string, string> files = [];

        foreach (string pattern in Extensions)
        {
            foreach (string file in Directory.EnumerateFiles(directory, pattern, SearchOption.AllDirectories))
            {
                string fileName = Path.GetFileName(file);
                if (file.Contains("node_modules") || file.Contains("bin") || file.Contains("obj"))
                    continue;
                if (fileName.EndsWith(".min.css") || fileName.EndsWith(".min.scss") || fileName.EndsWith(".min.less"))
                    continue;

                files[file] = File.ReadAllText(file);
            }
        }

        return files;
    }
}
