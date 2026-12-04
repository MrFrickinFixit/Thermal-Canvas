using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ThermalCanvas;

public sealed class SourceGutter : FrameworkElement
{
    private TextBox? editor;

    internal void Attach(TextBox source)
    {
        editor = source;
        source.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, _) => InvalidateVisual()));
        source.TextChanged += (_, _) => InvalidateVisual();
        source.SelectionChanged += (_, _) => InvalidateVisual();
    }

    protected override void OnRender(DrawingContext context)
    {
        if (editor is null || editor.LineCount < 1)
            return;

        int first = editor.GetFirstVisibleLineIndex();
        int last = editor.GetLastVisibleLineIndex();
        int selected = editor.GetLineIndexFromCharacterIndex(editor.SelectionStart);
        var typeface = new Typeface(editor.FontFamily, editor.FontStyle, editor.FontWeight, editor.FontStretch);
        double pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var normal = (Brush)FindResource("MutedBrush");
        var active = (Brush)FindResource("AccentBrush");

        context.PushClip(new RectangleGeometry(new Rect(RenderSize)));
        for (int line = Math.Max(0, first); line <= last && line < editor.LineCount; line++)
        {
            int index = editor.GetCharacterIndexFromLineIndex(line);
            Rect bounds = editor.GetRectFromCharacterIndex(index);
            if (bounds.IsEmpty)
                continue;

            var number = new FormattedText((line + 1).ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, typeface, editor.FontSize - 1, line == selected ? active : normal, pixelsPerDip);
            var point = editor.TranslatePoint(bounds.TopLeft, this);
            context.DrawText(number, new Point(Math.Max(1, ActualWidth - number.Width - 5),
                point.Y + (bounds.Height - number.Height) / 2));
        }

        context.Pop();
    }
}

public sealed class DotRuler : FrameworkElement
{
    private FrameworkElement? paper;
    private bool vertical;

    internal void Attach(FrameworkElement label, ScrollViewer scroll, bool isVertical)
    {
        paper = label;
        vertical = isVertical;
        scroll.ScrollChanged += (_, _) => InvalidateVisual();
        label.SizeChanged += (_, _) => InvalidateVisual();
    }

    protected override void OnRender(DrawingContext context)
    {
        if (paper is null || !paper.IsVisible)
            return;

        Point origin = paper.TranslatePoint(new Point(), this);
        Point unit = paper.TranslatePoint(vertical ? new Point(0, 1) : new Point(1, 0), this);
        double offset = vertical ? origin.Y : origin.X;
        double scale = vertical ? unit.Y - origin.Y : unit.X - origin.X;
        double viewport = vertical ? ActualHeight : ActualWidth;
        double thickness = vertical ? ActualWidth : ActualHeight;
        double labelLength = vertical ? paper.Height : paper.Width;
        if (scale <= 0 || viewport <= 0 || !double.IsFinite(labelLength))
            return;

        int major = scale < 0.12 ? 1000 : scale < 0.25 ? 500 : scale < 0.55 ? 200 : scale < 1.2 ? 100 : 50;
        int step = major / 5;
        int start = (int)Math.Max(0, Math.Ceiling(-offset / (scale * step)) * step);
        double end = Math.Min(labelLength, (viewport - offset) / scale);
        var ink = (Brush)FindResource("MutedBrush");
        var ticks = new Pen(ink, 0.8);
        var font = new Typeface("Consolas");
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        context.PushClip(new RectangleGeometry(new Rect(RenderSize)));
        for (int dot = start; dot <= end; dot += step)
        {
            double position = offset + dot * scale;
            bool labeled = dot % major == 0;
            double size = labeled ? 7 : 4;
            context.DrawLine(ticks, vertical ? new Point(thickness - size, position) : new Point(position, thickness - size),
                vertical ? new Point(thickness, position) : new Point(position, thickness));
            if (!labeled)
                continue;

            var text = new FormattedText(dot.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, font, 10, ink, dpi);
            context.DrawText(text, vertical ? new Point(Math.Max(1, thickness - size - text.Width - 2), position + 1)
                : new Point(position + 2, 1));
        }
        context.Pop();
    }
}
