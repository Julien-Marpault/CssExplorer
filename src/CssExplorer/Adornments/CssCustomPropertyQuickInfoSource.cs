using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using CssExplorer.Indexing;
using CssExplorer.Parsing;
using Microsoft.VisualStudio.PlatformUI;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Text.Formatting;

namespace CssExplorer.Adornments;

internal sealed class TooltipController
{
    private static readonly Regex VarPattern = new(@"var\(\s*(--[\w-]+)", RegexOptions.Compiled);

    private readonly IWpfTextView _textView;
    private readonly CssCustomPropertyIndexCache _indexCache;
    private Popup? _popup;
    private string? _currentProperty;
    private int _matchStart;
    private int _matchEnd;

    public TooltipController(IWpfTextView textView, CssCustomPropertyIndexCache indexCache)
    {
        _textView = textView;
        _indexCache = indexCache;
        _textView.MouseHover += OnMouseHover;
        _textView.VisualElement.PreviewMouseMove += OnMouseMove;
        _textView.VisualElement.MouseDown += OnMouseDown;
        _textView.Caret.PositionChanged += OnCaretPositionChanged;
        _textView.Closed += OnClosed;
    }

    private void OnMouseHover(object sender, MouseHoverEventArgs e)
    {
        try
        {
            SnapshotPoint position = new(_textView.TextSnapshot, e.Position);
            ITextSnapshotLine line = position.GetContainingLine();
            string lineText = line.GetText();
            int cursorInLine = position.Position - line.Start.Position;

            foreach (Match match in VarPattern.Matches(lineText))
            {
                if (cursorInLine < match.Index || cursorInLine > match.Index + match.Length)
                    continue;

                string propertyName = match.Groups[1].Value;

                if (propertyName == _currentProperty && _popup is { IsOpen: true })
                    return;

                HideTooltip();

                CssCustomPropertyIndex index = _indexCache.GetIndex(_textView.TextBuffer);

                IReadOnlyList<CssCustomPropertyLocation> declarations = index.Lookup(propertyName);
                if (declarations.Count == 0)
                    return;

                CssCustomPropertyLocation target = declarations[0];
                string resolvedChain = BuildResolutionChain(propertyName, index);
                Color? resolvedColor = CssColorResolver.Resolve(propertyName, index);

                _currentProperty = propertyName;
                _matchStart = line.Start.Position + match.Index;
                _matchEnd = line.Start.Position + match.Index + match.Length;
                ShowTooltip(propertyName, resolvedChain, target, resolvedColor);
                return;
            }

            HideTooltip();
        }
        catch
        {
        }
    }

    private void ShowTooltip(string propertyName, string resolvedChain,
        CssCustomPropertyLocation target, Color? resolvedColor)
    {
        System.Drawing.Color bgDraw = VSColorTheme.GetThemedColor(EnvironmentColors.ToolTipColorKey);
        System.Drawing.Color fgDraw = VSColorTheme.GetThemedColor(EnvironmentColors.ToolTipTextColorKey);
        System.Drawing.Color borderDraw = VSColorTheme.GetThemedColor(EnvironmentColors.ToolTipBorderColorKey);

        SolidColorBrush bgBrush = new(Color.FromArgb(bgDraw.A, bgDraw.R, bgDraw.G, bgDraw.B));
        SolidColorBrush fgBrush = new(Color.FromArgb(fgDraw.A, fgDraw.R, fgDraw.G, fgDraw.B));
        SolidColorBrush borderBrush = new(Color.FromArgb(borderDraw.A, borderDraw.R, borderDraw.G, borderDraw.B));

        StackPanel panel = new() { Margin = new Thickness(6) };

        StackPanel headerPanel = new() { Orientation = Orientation.Horizontal };

        if (resolvedColor.HasValue)
        {
            headerPanel.Children.Add(new Border
            {
                Width = 14,
                Height = 14,
                Background = new SolidColorBrush(resolvedColor.Value),
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 6, 0),
                CornerRadius = new CornerRadius(2),
                VerticalAlignment = VerticalAlignment.Center
            });
        }

        headerPanel.Children.Add(new TextBlock
        {
            Text = propertyName,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(0x4E, 0xC9, 0xB0)),
            VerticalAlignment = VerticalAlignment.Center
        });
        headerPanel.Children.Add(new TextBlock
        {
            Text = "  →  ",
            Foreground = fgBrush,
            VerticalAlignment = VerticalAlignment.Center
        });
        headerPanel.Children.Add(new TextBlock
        {
            Text = resolvedChain,
            Foreground = new SolidColorBrush(Color.FromRgb(0xD6, 0x9D, 0x85)),
            VerticalAlignment = VerticalAlignment.Center
        });
        panel.Children.Add(headerPanel);

        string fileName = Path.GetFileName(target.FilePath);
        panel.Children.Add(new TextBlock
        {
            Text = $"{fileName} ({target.Line + 1}:{target.Column + 1})",
            Foreground = fgBrush,
            FontSize = 11,
            Margin = new Thickness(0, 2, 0, 0),
            Opacity = 0.7
        });

        Border container = new()
        {
            Child = panel,
            Background = bgBrush,
            BorderBrush = borderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(3)
        };

        _popup = new Popup
        {
            Child = container,
            Placement = PlacementMode.Mouse,
            AllowsTransparency = true,
            IsOpen = true
        };

        _popup.MouseLeave += OnPopupMouseLeave;
    }

    private void HideTooltip()
    {
        _currentProperty = null;
        if (_popup != null)
        {
            _popup.MouseLeave -= OnPopupMouseLeave;
            _popup.IsOpen = false;
            _popup = null;
        }
    }

    private void OnMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_popup == null || !_popup.IsOpen)
            return;

        Point pos = e.GetPosition(_textView.VisualElement);
        ITextViewLine viewLine = _textView.TextViewLines.GetTextViewLineContainingYCoordinate(
            pos.Y + _textView.ViewportTop);
        if (viewLine is null)
        {
            HideTooltip();
            return;
        }

        SnapshotPoint? bufferPos = viewLine.GetBufferPositionFromXCoordinate(
            pos.X + _textView.ViewportLeft);
        if (!bufferPos.HasValue
            || bufferPos.Value.Position < _matchStart
            || bufferPos.Value.Position > _matchEnd)
        {
            HideTooltip();
        }
    }

    private void OnPopupMouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        HideTooltip();
    }

    private void OnMouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        HideTooltip();
    }

    private void OnCaretPositionChanged(object sender, CaretPositionChangedEventArgs e)
    {
        HideTooltip();
    }

    private void OnClosed(object sender, EventArgs e)
    {
        HideTooltip();
        _textView.MouseHover -= OnMouseHover;
        _textView.VisualElement.PreviewMouseMove -= OnMouseMove;
        _textView.VisualElement.MouseDown -= OnMouseDown;
        _textView.Caret.PositionChanged -= OnCaretPositionChanged;
        _textView.Closed -= OnClosed;
    }

    private static string BuildResolutionChain(string propertyName, CssCustomPropertyIndex index)
    {
        System.Text.StringBuilder chain = new();
        string current = propertyName;

        for (int i = 0; i < 10; i++)
        {
            IReadOnlyList<CssCustomPropertyLocation> locations = index.Lookup(current);
            if (locations.Count == 0)
                break;

            string value = locations[0].Value.Trim();

            if (chain.Length > 0)
                chain.Append(" → ");
            chain.Append(value);

            Match varMatch = VarPattern.Match(value);
            if (varMatch.Success)
            {
                current = varMatch.Groups[1].Value;
                continue;
            }

            break;
        }

        return chain.Length > 0 ? chain.ToString() : "?";
    }
}
