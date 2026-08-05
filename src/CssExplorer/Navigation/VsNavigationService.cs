using System;
using System.ComponentModel.Composition;
using System.IO;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.TextManager.Interop;

namespace CssExplorer.Navigation;

[Export(typeof(INavigationService))]
internal sealed class VsNavigationService : INavigationService
{
    public void NavigateTo(string filePath, int line, int column)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        Log($"NavigateTo: {filePath} ({line},{column})");

        VsShellUtilities.OpenDocument(
            ServiceProvider.GlobalProvider,
            filePath,
            Guid.Empty,
            out _,
            out _,
            out IVsWindowFrame frame);

        if (frame == null)
        {
            Log("ERROR: frame is null after OpenDocument");
            return;
        }

        frame.Show();

        frame.GetProperty((int)__VSFPROPID.VSFPROPID_DocData, out object docData);

        if (docData is not IVsTextBuffer vsBuffer)
        {
            Log("ERROR: docData is not IVsTextBuffer");
            return;
        }

        IVsTextManager textMgr = (IVsTextManager)
            Package.GetGlobalService(typeof(SVsTextManager));

        if (textMgr == null)
        {
            Log("ERROR: SVsTextManager is null");
            return;
        }

        Guid guidNull = Guid.Empty;
        textMgr.NavigateToLineAndColumn(vsBuffer, ref guidNull, line, column, line, column);
        Log("Navigation successful");
    }

    private static void Log(string message) => Diagnostics.CssLog.Write("Nav", message);
}
