using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ThermalCanvas;

internal static class BarcodePreview
{
    public static FrameworkElement Draw(IEnumerable<int> widths, int height, string caption, bool above)
    {
        int x = 0;
        bool bar = true;
        var geometry = new StreamGeometry();
        using (StreamGeometryContext drawing = geometry.Open())
        {
            foreach (int width in widths)
            {
                if (bar)
                {
                    drawing.BeginFigure(new Point(x, 0), true, true);
                    drawing.LineTo(new Point(x + width, 0), false, false);
                    drawing.LineTo(new Point(x + width, height), false, false);
                    drawing.LineTo(new Point(x, height), false, false);
                }
                x += width;
                bar = !bar;
            }
        }

        geometry.Freeze();
        var image = new Image
        {
            Source = new DrawingImage(new GeometryDrawing(Brushes.Black, null, geometry)),
            Width = x, Height = height, Stretch = Stretch.None
        };
        RenderOptions.SetEdgeMode(image, EdgeMode.Aliased);

        var field = new StackPanel { Width = x, Background = Brushes.Transparent };
        if (caption.Length == 0)
            field.Children.Add(image);
        else
        {
            var text = new TextBlock { Text = caption, FontSize = 14, TextAlignment = TextAlignment.Center, Foreground = Brushes.Black };
            field.Children.Add(above ? text : image);
            field.Children.Add(above ? image : text);
        }
        return field;
    }
}
