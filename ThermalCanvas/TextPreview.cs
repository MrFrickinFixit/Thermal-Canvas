using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ThermalCanvas;

internal static class TextPreview
{
    public static FrameworkElement Draw(string data, int fontHeight, int fontWidth, ZplCommand? block)
    {
        double scale = fontWidth > 0 ? (double)fontWidth / fontHeight : 1;
        var text = new FormattedText(data, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Arial"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
            fontHeight, Brushes.Black, 1);
        text.Trimming = TextTrimming.None;

        double width = text.WidthIncludingTrailingWhitespace * scale;
        if (block is not null)
        {
            width = Math.Clamp(block.Number(0), 0, 32000);
            if (width == 0 || width < fontWidth)
                return new Border();

            text.MaxTextWidth = width / scale;
            text.MaxLineCount = Math.Clamp(block.Number(1, 1), 1, 9999);
            text.LineHeight = Math.Max(1, (double)fontHeight + block.Number(2));
            text.TextAlignment = block.Part(3).ToUpperInvariant() switch
            {
                "C" => TextAlignment.Center,
                "R" => TextAlignment.Right,
                "J" => TextAlignment.Justify,
                _ => TextAlignment.Left
            };
        }

        double height = text.Height;
        var drawing = new DrawingGroup();
        using (DrawingContext context = drawing.Open())
        {
            context.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, width, height));
            context.PushClip(new RectangleGeometry(new Rect(0, 0, width, height)));
            context.PushTransform(new ScaleTransform(scale, 1));
            context.DrawText(text, new Point());
            context.Pop();
            context.Pop();
        }

        return new Image { Source = new DrawingImage(drawing), Width = width, Height = height, Stretch = Stretch.None };
    }
}
