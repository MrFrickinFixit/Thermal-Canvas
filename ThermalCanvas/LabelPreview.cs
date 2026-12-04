using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ThermalCanvas;

internal static class LabelPreview
{
    public static string Draw(Canvas paper, IReadOnlyList<ZplCommand> commands, int width, int height, IReadOnlyDictionary<string, string> variables)
    {
        paper.Children.Clear();
        paper.Width = Math.Clamp(commands.LastOrDefault(c => c.Code == "^PW")?.Number(0, width) ?? width, 1, 30000);
        paper.Height = Math.Clamp(commands.LastOrDefault(c => c.Code == "^LL")?.Number(0, height) ?? height, 1, 30000);

        int x = 0, y = 0, fontSize = 30, barcodeHeight = 80, defaultBarcodeHeight = 80;
        Point home = Home(commands);
        int moduleWidth = 2;
        double wideRatio = 3;
        string defaultRotation = "N";
        ZplCommand? block = null, barcodeCommand = null;
        int defaultFontHeight = 30, defaultFontWidth = 0, fontWidth = 0;
        string rotation = "N", escape = "", barcode = "";
        ZplCommand? origin = null;
        var omitted = new SortedSet<string>();

        void Place(FrameworkElement element, ZplCommand drawable)
        {
            Canvas.SetLeft(element, x + home.X);
            Canvas.SetTop(element, y + home.Y);
            element.Tag = drawable;
            paper.Children.Add(element);
        }

        foreach (ZplCommand command in commands)
        {
            switch (command.Code)
            {
                case "^LH":
                case "^LS":
                case "^LT":
                case "^PO" when command.Part(0).Equals("N", StringComparison.OrdinalIgnoreCase):
                    break;
                case "^FW":
                    defaultRotation = rotation = command.Part(0);
                    break;
                case "^FB":
                    block = command;
                    break;
                case "^FO":
                case "^FT":
                    origin = command;
                    x = command.Number(0);
                    y = command.Number(1);
                    break;
                case "^CF":
                    defaultFontHeight = fontSize = Math.Clamp(command.Number(1, defaultFontHeight), 1, 3000);
                    defaultFontWidth = fontWidth = Math.Clamp(command.Number(2, defaultFontWidth), 0, 3000);
                    break;
                case var font when ZplProperties.IsFont(font):
                    rotation = command.Part(0) is { Length: > 0 } angle ? angle : defaultRotation;
                    fontSize = Math.Clamp(command.Number(1, defaultFontHeight), 1, 3000);
                    fontWidth = Math.Clamp(command.Number(2, defaultFontWidth), 0, 3000);
                    break;
                case "^GB":
                case "^GC":
                case "^GE":
                    bool circle = command.Code == "^GC";
                    Shape shape = command.Code == "^GB" ? new Rectangle() : new Ellipse();
                    int thickness = Math.Clamp(command.Number(circle ? 1 : 2, 1), 1, 32000);
                    int minSize = command.Code == "^GB" ? thickness : 1;
                    shape.Width = Math.Clamp(command.Number(0, minSize), minSize, 32000);
                    shape.Height = circle ? shape.Width : Math.Clamp(command.Number(1, minSize), minSize, 32000);
                    Brush ink = command.Part(circle ? 2 : 3).Equals("W", StringComparison.OrdinalIgnoreCase)
                        ? Brushes.White : Brushes.Black;
                    if (shape is Rectangle box)
                    {
                        int rounding = Math.Clamp(command.Number(4), 0, 8);
                        box.RadiusX = box.RadiusY = Math.Min(box.Width, box.Height) * rounding / 16;
                    }
                    bool solid = Math.Min(shape.Width, shape.Height) <= thickness * 2;
                    shape.Stroke = ink;
                    shape.StrokeThickness = solid ? 0 : thickness;
                    shape.Fill = solid ? ink : Brushes.Transparent;
                    Place(shape, command);
                    break;
                case "^GF":
                    if (RasterGraphic.Read(command) is { } graphic)
                    {
                        var image = graphic.Draw();
                        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
                        Place(image, command);
                    }
                    else
                        omitted.Add(command.Code);
                    break;
                case "^BY":
                    moduleWidth = Math.Clamp(command.Number(0, moduleWidth), 1, 10);
                    if (double.TryParse(command.Part(1), System.Globalization.NumberStyles.AllowDecimalPoint,
                        System.Globalization.CultureInfo.InvariantCulture, out double ratio))
                        wideRatio = Math.Clamp(ratio, 2, 3);
                    defaultBarcodeHeight = Math.Clamp(command.Number(2, 80), 1, 3000);
                    break;
                case "^BC":
                case "^B3":
                case "^BQ":
                    barcodeCommand = command;
                    barcode = command.Code switch { "^BC" => "Code 128", "^B3" => "Code 39", _ => "QR code" };
                    barcodeHeight = command.Code == "^BQ" ? Math.Clamp(command.Number(2, 3), 1, 10) * 25 :
                        Math.Clamp(command.Number(command.Code == "^BC" ? 1 : 2, defaultBarcodeHeight), 1, 3000);
                    break;
                case "^FH":
                    escape = command.Arguments.Length == 0 ? "_" : command.Arguments[..1];
                    break;
                case "^FD":
                    string data = Zpl.DecodeField(TemplateVariables.Substitute(command.Arguments, variables), escape);
                    FrameworkElement? bars = barcodeCommand?.Code switch
                    {
                        "^BC" => Code128Preview.Draw(data, barcodeCommand, moduleWidth, barcodeHeight),
                        "^B3" => Code39Preview.Draw(data, barcodeCommand, moduleWidth, wideRatio, barcodeHeight),
                        _ => null
                    };
                    if (bars is not null && barcodeCommand is not null)
                    {
                        bars.RenderTransform = Rotate(barcodeCommand.Part(0) is { Length: > 0 } orientation ? orientation : defaultRotation);
                        Place(bars, command);
                    }
                    else if (barcode.Length > 0)
                    {
                        if (barcodeCommand is not null)
                            omitted.Add(barcodeCommand.Code);
                        Place(new Border
                        {
                            Padding = new Thickness(8),
                            BorderBrush = Brushes.SlateGray,
                            Background = Brushes.WhiteSmoke,
                            BorderThickness = new Thickness(1),
                            MinHeight = barcodeHeight,
                            MaxWidth = 450,
                            Child = new TextBlock
                            {
                                Text = $"{barcode} placeholder\n{data}",
                                TextWrapping = TextWrapping.Wrap,
                                VerticalAlignment = VerticalAlignment.Center,
                                FontSize = 17
                            }
                        }, command);
                    }
                    else
                    {
                        var field = TextPreview.Draw(data, fontSize, fontWidth, block);
                        field.RenderTransform = Rotate(rotation);
                        if (origin?.Code == "^FT")
                            field.Margin = new Thickness(0, -fontSize, 0, 0);
                        Place(field, command);
                    }
                    break;
                case "^FS":
                    barcode = "";
                    escape = "";
                    rotation = defaultRotation;
                    barcodeCommand = null;
                    block = null;
                    fontSize = defaultFontHeight;
                    fontWidth = defaultFontWidth;
                    origin = null;
                    x = y = 0;
                    break;
                case "^PW":
                case "^LL":
                case "^CI":
                case "^FX":
                case "^PQ":
                case "^PR":
                case "^MD":
                case "^MM":
                case "^MN":
                case "^MT":
                    break;
                default:
                    omitted.Add(command.Code);
                    break;
            }
        }

        return omitted.Count == 0 ? "" : " Preview skipped " + string.Join(", ", omitted) + ".";
    }
    internal static Point Home(IReadOnlyList<ZplCommand> commands)
    {
        var home = commands.LastOrDefault(c => c.Code == "^LH");
        return new Point(
            (home?.Number(0) ?? 0) - (double)(commands.LastOrDefault(c => c.Code == "^LS")?.Number(0) ?? 0),
            (home?.Number(1) ?? 0) + (double)(commands.LastOrDefault(c => c.Code == "^LT")?.Number(0) ?? 0));
    }

    private static RotateTransform Rotate(string orientation) =>
        new(orientation.ToUpperInvariant() switch { "R" => 90, "I" => 180, "B" => 270, _ => 0 });
}






