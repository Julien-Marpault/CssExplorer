using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Text.RegularExpressions;
using System.Windows.Threading;
using CssExplorer.Indexing;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Text.Tagging;
using Microsoft.VisualStudio.Utilities;

namespace CssExplorer.Adornments;

[Export(typeof(ITaggerProvider))]
[ContentType("css")]
[TagType(typeof(ClassificationTag))]
internal sealed class CssCustomPropertyTaggerProvider : ITaggerProvider
{
    [Import]
    internal IClassificationTypeRegistryService ClassificationRegistry { get; set; } = null!;

    [Import]
    internal CssCustomPropertyIndexCache IndexCache { get; set; } = null!;

    public ITagger<T>? CreateTagger<T>(ITextBuffer buffer) where T : ITag
    {
        IClassificationType classificationType =
            ClassificationRegistry.GetClassificationType(CssCustomPropertyClassificationDefinition.ClassificationTypeName);

        return new CssCustomPropertyTagger(buffer, classificationType, IndexCache) as ITagger<T>;
    }
}

internal sealed class CssCustomPropertyTagger : ITagger<ClassificationTag>
{
    private static readonly Regex VarPattern = new(@"var\(\s*(--[\w-]+)", RegexOptions.Compiled);

    private readonly ITextBuffer _buffer;
    private readonly ClassificationTag _tag;
    private readonly CssCustomPropertyIndexCache _indexCache;
    private readonly DispatcherTimer _debounceTimer;

    public CssCustomPropertyTagger(ITextBuffer buffer, IClassificationType classificationType, CssCustomPropertyIndexCache indexCache)
    {
        _buffer = buffer;
        _tag = new ClassificationTag(classificationType);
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

    public IEnumerable<ITagSpan<ClassificationTag>> GetTags(NormalizedSnapshotSpanCollection spans)
    {
        CssCustomPropertyIndex? index = null;

        foreach (SnapshotSpan span in spans)
        {
            string text = span.GetText();
            MatchCollection matches = VarPattern.Matches(text);

            foreach (Match match in matches)
            {
                Group group = match.Groups[1];
                string propertyName = group.Value;

                index ??= _indexCache.GetIndex(_buffer);

                if (!index.HasProperty(propertyName))
                    continue;

                int start = span.Start.Position + group.Index;
                SnapshotSpan propertySpan = new(span.Snapshot, start, group.Length);
                yield return new TagSpan<ClassificationTag>(propertySpan, _tag);
            }
        }
    }
}
