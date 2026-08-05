using System;
using System.ComponentModel.Composition;
using System.Windows.Input;
using CssExplorer.Indexing;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Utilities;

namespace CssExplorer.Navigation;

[Export(typeof(IKeyProcessorProvider))]
[ContentType("css")]
[TextViewRole(PredefinedTextViewRoles.Document)]
[Name("CssExplorer.GoToDefinitionKeyProcessor")]
internal sealed class CssGoToDefinitionKeyProcessorProvider : IKeyProcessorProvider
{
    [Import]
    internal CssCustomPropertyIndexCache IndexCache { get; set; } = null!;

    [Import]
    internal INavigationService Navigation { get; set; } = null!;

    public KeyProcessor GetAssociatedProcessor(IWpfTextView wpfTextView)
    {
        return new CssGoToDefinitionKeyProcessor(wpfTextView, IndexCache, Navigation);
    }
}

internal sealed class CssGoToDefinitionKeyProcessor(IWpfTextView textView, CssCustomPropertyIndexCache indexCache, INavigationService navigation) : KeyProcessor
{
    private readonly IWpfTextView _textView = textView;
    private readonly CssCustomPropertyIndexCache _indexCache = indexCache;
    private readonly INavigationService _navigation = navigation;

    public override void KeyDown(KeyEventArgs args)
    {
        if (args.Key == Key.F12)
        {
            try
            {
                ITextSnapshot snapshot = _textView.TextBuffer.CurrentSnapshot;
                string text = snapshot.GetText();
                int cursorPosition = _textView.Caret.Position.BufferPosition.Position;

                _textView.TextBuffer.Properties.TryGetProperty(typeof(ITextDocument), out ITextDocument? document);
                string? currentFilePath = document?.FilePath;

                CssCustomPropertyIndex index = _indexCache.GetIndex(_textView.TextBuffer);
                CssGoToDefinitionHandler handler = new(index, _navigation);
                bool handled = handler.Execute(text, cursorPosition, currentFilePath);

                if (handled)
                {
                    args.Handled = true;
                }
            }
            catch (Exception ex)
            {
                Log($"Error: {ex}");
            }
        }

        base.KeyDown(args);
    }

    private static void Log(string message) => Diagnostics.CssLog.Write("F12", message);
}
