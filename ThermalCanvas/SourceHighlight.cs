using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace ThermalCanvas;

internal sealed class SourceHighlight : Adorner
{
    private static readonly Brush Fill = MakeBrush(47, 0, 130, 115);
    private static readonly Pen Outline = new(MakeBrush(200, 0, 116, 103), 1);
    private readonly TextBox editor;
    private int start;
    private int length;

    public SourceHighlight(TextBox editor) : base(editor)
    {
        this.editor = editor;
        IsHitTestVisible = false;
        editor.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, _) => InvalidateVisual()));
        editor.SizeChanged += (_, _) => InvalidateVisual();
        editor.IsKeyboardFocusWithinChanged += (_, _) => InvalidateVisual();
    }

    public void SetRange(int offset, int count)
    {
        start = offset;
        length = count;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext context)
    {
        if (length <= 0 || start < 0 || length > editor.Text.Length - start || editor.IsKeyboardFocusWithin)
            return;

        Rect viewport = EditorViewport();
        if (viewport.IsEmpty || viewport.Width < 1 || viewport.Height < 1)
            return;

        int first = Math.Max(editor.GetFirstVisibleLineIndex(), editor.GetLineIndexFromCharacterIndex(start));
        int last = Math.Min(editor.GetLastVisibleLineIndex(), editor.GetLineIndexFromCharacterIndex(start + length - 1));
        if (first < 0 || last < first)
            return;

        context.PushClip(new RectangleGeometry(viewport));
        for (int line = first; line <= last; line++)
        {
            int lineStart = editor.GetCharacterIndexFromLineIndex(line);
            int from = Math.Max(start, lineStart);
            int to = Math.Min(start + length, lineStart + editor.GetLineLength(line));
            while (to > from && editor.Text[to - 1] is '\r' or '\n')
                to--;
            if (to <= from)
                continue;

            Rect left = editor.GetRectFromCharacterIndex(from);
            Rect right = editor.GetRectFromCharacterIndex(to - 1, trailingEdge: true);
            if (left.IsEmpty || right.IsEmpty)
                continue;

            var bounds = new Rect(Math.Min(left.X, right.X), left.Y, Math.Max(1, Math.Abs(right.X - left.X)), left.Height);
            context.DrawRectangle(Fill, Outline, bounds);
        }
        context.Pop();
    }

    private Rect EditorViewport()
    {
        if (editor.Template.FindName("PART_ContentHost", editor) is ScrollViewer scroll &&
            scroll.Template.FindName("PART_ScrollContentPresenter", scroll) is ScrollContentPresenter viewport)
        {
            return viewport.TransformToAncestor(editor).TransformBounds(new Rect(viewport.RenderSize));
        }

        return new Rect(editor.RenderSize);
    }

    private static Brush MakeBrush(byte alpha, byte red, byte green, byte blue)
    {
        var brush = new SolidColorBrush(Color.FromArgb(alpha, red, green, blue));
        brush.Freeze();
        return brush;
    }
}
