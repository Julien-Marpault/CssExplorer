using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using CssExplorer.Indexing;
using CssExplorer.Parsing;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Text.Tagging;
using Microsoft.VisualStudio.Utilities;

namespace CssExplorer.Adornments;

[Export(typeof(IViewTaggerProvider))]
[ContentType("css")]
[TagType(typeof(IntraTextAdornmentTag))]
internal sealed class CssColorAdornmentTaggerProvider : IViewTaggerProvider
{
    [Import]
    internal CssCustomPropertyIndexCache IndexCache { get; set; } = null!;

    public ITagger<T>? CreateTagger<T>(ITextView textView, ITextBuffer buffer) where T : ITag
    {
        if (textView.TextBuffer != buffer)
            return null;

        if (textView is IWpfTextView wpfTextView)
        {
            wpfTextView.Properties.GetOrCreateSingletonProperty(
                () => new TooltipController(wpfTextView, IndexCache));
        }

        return new CssColorAdornmentTagger(buffer, IndexCache) as ITagger<T>;
    }
}

internal sealed class CssColorAdornmentTagger : ITagger<IntraTextAdornmentTag>
{
    private static readonly Regex VarPattern = new(@"var\(\s*(--[\w-]+)", RegexOptions.Compiled);
    private static readonly Regex ColorLiteralPattern = new(
        @"(#(?:[0-9a-fA-F]{3,4}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8}))\b" +
        @"|(?:rgba?|hsla?|hwb|lab|lch|oklab|oklch|color|color-mix)\([^)]*(?:\([^)]*\))*[^)]*\)",
        RegexOptions.Compiled);

    private readonly ITextBuffer _buffer;
    private readonly CssCustomPropertyIndexCache _indexCache;
    private readonly DispatcherTimer _debounceTimer;

    public CssColorAdornmentTagger(ITextBuffer buffer, CssCustomPropertyIndexCache indexCache)
    {
        _buffer = buffer;
        _indexCache = indexCache;
        _debounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _debounceTimer.Tick += OnDebounceElapsed;
        _buffer.Changed += OnBufferChanged;
        _indexCache.IndexRefreshed += OnIndexRefreshed;
    }

    public event EventHandler<SnapshotSpanEventArgs>? TagsChanged;

    private void OnBufferChanged(object sender, TextContentChangedEventArgs e)
    {
        _debounceTimer.Stop();
        _debounceTimer.Start();
    }

    private void OnIndexRefreshed(object? sender, EventArgs e)
    {
        RaiseTagsChanged();
    }

    private void OnDebounceElapsed(object? sender, EventArgs e)
    {
        _debounceTimer.Stop();
        RaiseTagsChanged();
    }

    private void RaiseTagsChanged()
    {
        TagsChanged?.Invoke(this,
            new SnapshotSpanEventArgs(new SnapshotSpan(_buffer.CurrentSnapshot, 0, _buffer.CurrentSnapshot.Length)));
    }

    public IEnumerable<ITagSpan<IntraTextAdornmentTag>> GetTags(NormalizedSnapshotSpanCollection spans)
    {
        if (spans.Count == 0)
            yield break;

        CssCustomPropertyIndex? index = null;

        foreach (SnapshotSpan span in spans)
        {
            string text = span.GetText();

            foreach (Match match in VarPattern.Matches(text))
            {
                Group nameGroup = match.Groups[1];
                string propertyName = nameGroup.Value;

                index ??= _indexCache.GetIndex(_buffer);

                Color? resolved = CssColorResolver.Resolve(propertyName, index);
                if (resolved == null)
                    continue;

                int absoluteStart = span.Start.Position + match.Index;
                SnapshotSpan adornmentSpan = new(span.Snapshot, absoluteStart, 0);

                UIElement swatch = CreateSwatch(resolved.Value);
                yield return new TagSpan<IntraTextAdornmentTag>(
                    adornmentSpan,
                    new IntraTextAdornmentTag(swatch, null));
            }

            foreach (Match match in ColorLiteralPattern.Matches(text))
            {
                string colorText = match.Value;
                if (!CssColorParser.TryParse(colorText, out Color color))
                    continue;

                int absoluteStart = span.Start.Position + match.Index;
                SnapshotSpan adornmentSpan = new(span.Snapshot, absoluteStart, 0);

                UIElement swatch = CreateSwatch(color);
                yield return new TagSpan<IntraTextAdornmentTag>(
                    adornmentSpan,
                    new IntraTextAdornmentTag(swatch, null));
            }
        }
    }

    private static UIElement CreateSwatch(Color color)
    {
        return new Border
        {
            Width = 12,
            Height = 12,
            Background = new SolidColorBrush(color),
            BorderBrush = Brushes.White,
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 0, 3, 3),
            CornerRadius = new CornerRadius(2),
            VerticalAlignment = VerticalAlignment.Center
        };
    }
}
