using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace ThermalCanvas;

internal sealed record ZplCommand(string Code, string Arguments, int Offset, int Length)
{
    private string[] Parts { get; } = Arguments.Split(',');
    public string Part(int index) => index < Parts.Length ? Parts[index].Trim() : "";
    public int Number(int index, int fallback = 0) =>
        int.TryParse(Part(index), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : fallback;
}

internal sealed record ZplLabel(int Start, int End, List<ZplCommand> Commands);

internal sealed record ZplField(ZplCommand Drawable, List<ZplCommand> Commands, int SourceStart, int SourceEnd)
{
    public ZplCommand? Origin => Commands.LastOrDefault(c => c.Code is "^FO" or "^FT");
    public int X => Origin?.Number(0) ?? 0;
    public int Y => Origin?.Number(1) ?? 0;

    public string Name => Drawable.Code switch
    {
        "^GF" => "Image",
        "^GB" => "Box",
        "^GC" => "Circle",
        "^GE" => "Ellipse",
        _ => Commands.LastOrDefault(c => c.Code is "^BC" or "^B3" or "^BQ")?.Code switch
        {
            "^BC" => "Code 128",
            "^B3" => "Code 39",
            "^BQ" => "QR code",
            _ => "Text"
        }
    };

    public override string ToString() => $"{Name}  ({X}, {Y})";
}

internal static class Zpl
{
    private static readonly Regex Tokens = new(@"[\^~](?:A@|[A-Z][A-Z0-9])[^\^~]*",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static List<ZplLabel> ReadLabels(string source)
    {
        var labels = new List<ZplLabel>();
        List<ZplCommand>? current = null;
        int start = 0;
        foreach (Match match in Tokens.Matches(source))
        {
            string code = match.Value[..3].ToUpperInvariant();
            if (code == "^XA")
            {
                current = new();
                start = match.Index + 3;
                continue;
            }
            if (code == "^XZ" && current is not null)
            {
                labels.Add(new(start, match.Index, current));
                current = null;
                continue;
            }
            if (current is null)
                continue;

            string arguments = match.Value[3..].TrimEnd('\r', '\n');
            current.Add(new(code, arguments, match.Index + 3, arguments.Length));
        }
        return labels;
    }

    public static List<ZplField> ReadFields(ZplLabel? label)
    {
        var fields = new List<ZplField>();
        if (label is null)
            return fields;

        var pending = new List<ZplCommand>();
        int firstFieldCommand = 0;
        for (int index = 0; index < label.Commands.Count; index++)
        {
            ZplCommand command = label.Commands[index];
            if (command.Code == "^FS")
            {
                pending.Clear();
                firstFieldCommand = 0;
                continue;
            }

            pending.Add(command);
            if (command.Code is "^FD" or "^GB" or "^GC" or "^GE" or "^GF")
            {
                var start = pending.Skip(firstFieldCommand).First(candidate => candidate == command ||
                    candidate.Code is "^FO" or "^FT" or "^FB" or "^FH" or "^FR" or "^BY" or "^BC" or "^B3" or "^BQ" ||
                    ZplProperties.IsFont(candidate.Code));
                int end = index + 1 < label.Commands.Count && label.Commands[index + 1].Code == "^FS"
                    ? label.Commands[index + 1].Offset
                    : command.Offset + command.Length;
                fields.Add(new(command, new(pending), start.Offset - 3, end));
                firstFieldCommand = pending.Count;
            }
        }

        return fields;
    }

    public static string DecodeField(string value, string escape)
    {
        if (escape.Length == 0)
            return value;

        var result = new StringBuilder();
        for (int i = 0; i < value.Length; i++)
        {
            if (value[i].ToString() == escape && i + 2 < value.Length &&
                byte.TryParse(value.AsSpan(i + 1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte data))
            {
                result.Append((char)data);
                i += 2;
            }
            else
            {
                result.Append(value[i]);
            }
        }
        return result.ToString();
    }
}

