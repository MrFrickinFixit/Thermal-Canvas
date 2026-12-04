using System;
using System.Text;

namespace ThermalCanvas;

internal static class LabelDesign
{
    public static readonly string[] Tools =
        ["Text", "Box", "Code 128", "QR code", "Circle", "Ellipse", "Code 39", "Horizontal line", "Vertical line", "Text block"];

    public static string Field(int tool, int x, int y, int dpi)
    {
        int Scale(int dots) => Math.Max(1, (int)Math.Round(dots * dpi / 203.0));
        string command = tool switch
        {
            0 => FormattableString.Invariant($"^A0N,{Scale(35)},{Scale(35)}^FDLabel text"),
            1 => FormattableString.Invariant($"^GB{Scale(250)},{Scale(100)},{Scale(3)}"),
            2 => FormattableString.Invariant($"^BY{Math.Clamp(Scale(2), 1, 10)}^BCN,{Scale(80)},Y,N,N^FD123456"),
            3 => FormattableString.Invariant($"^BQN,2,{Math.Clamp(Scale(5), 1, 10)}^FDLA,https://example.com"),
            4 => FormattableString.Invariant($"^GC{Scale(90)},{Scale(3)},B"),
            5 => FormattableString.Invariant($"^GE{Scale(140)},{Scale(80)},{Scale(3)},B"),
            6 => FormattableString.Invariant($"^BY{Math.Clamp(Scale(2), 1, 10)}^B3N,N,{Scale(80)},Y,N^FD123456"),
            7 => FormattableString.Invariant($"^GB{Scale(220)},0,{Scale(3)}"),
            8 => FormattableString.Invariant($"^GB0,{Scale(130)},{Scale(3)}"),
            9 => FormattableString.Invariant($"^A0N,{Scale(30)},{Scale(30)}^FB{Scale(320)},3,0,L,0^FDText block"),
            _ => throw new ArgumentOutOfRangeException(nameof(tool))
        };
        return FormattableString.Invariant($"^FO{x},{y}{command}^FS");
    }

    public static string Build(int width, int height, int dpi, int starter)
    {
        var source = new StringBuilder();
        source.AppendLine("^XA").AppendLine("^CI28");
        source.AppendLine(FormattableString.Invariant($"^PW{width}"));
        source.AppendLine(FormattableString.Invariant($"^LL{height}"));
        if (starter != 0)
        {
            int margin = Math.Max(2, Math.Min(width, height) / 18);
            int usable = width - margin * 2;
            int mainFont = Math.Max(1, Math.Min(dpi / 4, Math.Min(height / 7, usable / 16)));
            int smallFont = Math.Max(1, mainFont * 2 / 3);
            int stroke = Math.Max(1, mainFont / 15);

            void Text(int y, int font, string content) =>
                source.AppendLine(FormattableString.Invariant($"^FO{margin},{y}^A0N,{font},{font}^FB{usable},1,0,L^FD{content}^FS"));

            void Rule(int y) =>
                source.AppendLine(FormattableString.Invariant($"^FO{margin},{y}^GB{usable},0,{stroke}^FS"));

            switch (starter)
            {
                case 1:
                    Text(margin, mainFont, "{{PRODUCT}}");
                    Text(height / 4, smallFont, "SKU: {{SKU}}");
                    break;
                case 2:
                    Text(margin, mainFont, "ASSET TAG");
                    Text(height / 4, smallFont, "ID: {{ASSET_ID}}");
                    break;
                case 3:
                    Text(margin, mainFont, "SHIP TO");
                    Text(height / 4, smallFont, "{{RECIPIENT}}");
                    Text(height / 3, smallFont, "{{ADDRESS}}");
                    Rule(height / 2);
                    Text(height * 5 / 8, smallFont, "REF: {{REFERENCE}}");
                    break;
            }

            if (starter is 1 or 2)
            {
                Rule(height * 2 / 5);
                int module = Math.Clamp(usable / 180, 1, Math.Min(10, Math.Max(1, dpi / 100)));
                int barHeight = Math.Max(1, height / 4);
                string data = starter == 1 ? "{{SKU}}" : "{{ASSET_ID}}";
                source.AppendLine(FormattableString.Invariant(
                    $"^FO{margin},{height / 2}^BY{module}^BCN,{barHeight},Y,N,N,A^FD{data}^FS"));
            }
        }

        return source.AppendLine("^XZ").ToString();
    }
}

