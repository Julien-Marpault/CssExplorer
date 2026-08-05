using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Threading;

namespace CssExplorer.Indexing;

[Export(typeof(CssCustomPropertyIndexCache))]
[PartCreationPolicy(CreationPolicy.Shared)]
internal sealed class CssCustomPropertyIndexCache
{
    private static readonly TimeSpan DiskCacheTtl = TimeSpan.FromSeconds(5);

    [Import]
    internal IWorkspaceScanner Scanner { get; set; } = null!;

    private CssCustomPropertyIndex _diskIndex = new(new Dictionary<string, string>());
    private string? _solutionDir;
    private bool _solutionDirResolved;
    private bool _refreshing;
    private DateTime _lastRefreshTime = DateTime.MinValue;
    private string? _overlayFilePath;
    private int _overlayVersion = -1;
    private CssCustomPropertyIndex? _overlayIndex;
    private JoinableTask? _refreshTask;

    public event EventHandler? IndexRefreshed;

    public CssCustomPropertyIndex GetIndex(ITextBuffer? activeBuffer = null)
    {
        EnsureSolutionDir();
        TriggerBackgroundRefreshIfStale();
        return GetWithOverlay(activeBuffer);
    }

    private void EnsureSolutionDir()
    {
        if (_solutionDirResolved)
            return;

        _solutionDir = Scanner.GetSolutionDirectory();
        _solutionDirResolved = true;
    }

    private void TriggerBackgroundRefreshIfStale()
    {
        if (_refreshing || _solutionDir == null)
            return;

        if (DateTime.UtcNow - _lastRefreshTime <= DiskCacheTtl)
            return;

        _refreshing = true;
        string dir = _solutionDir;

#pragma warning disable VSSDK007 // Intentional fire-and-forget background refresh
        _refreshTask = ThreadHelper.JoinableTaskFactory.RunAsync(async () =>
        {
#pragma warning restore VSSDK007
            IDictionary<string, string> files = await Task.Run(() => SolutionWorkspaceScanner.ScanDirectory(dir));
            CssCustomPropertyIndex newIndex = new(files);

            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            _diskIndex = newIndex;
            _lastRefreshTime = DateTime.UtcNow;
            _refreshing = false;
            _overlayIndex = null;
            IndexRefreshed?.Invoke(this, EventArgs.Empty);
        });
    }

    private CssCustomPropertyIndex GetWithOverlay(ITextBuffer? activeBuffer)
    {
        if (activeBuffer == null)
            return _diskIndex;

        if (!activeBuffer.Properties.TryGetProperty(typeof(ITextDocument), out ITextDocument doc))
            return _diskIndex;

        string filePath = doc.FilePath;
        int bufferVersion = activeBuffer.CurrentSnapshot.Version.VersionNumber;

        if (_overlayIndex != null && filePath == _overlayFilePath && bufferVersion == _overlayVersion)
            return _overlayIndex;

        _overlayFilePath = filePath;
        _overlayVersion = bufferVersion;
        _overlayIndex = _diskIndex.WithFileOverlay(filePath, activeBuffer.CurrentSnapshot.GetText());
        return _overlayIndex;
    }
}
