using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ThermalCanvas;

internal sealed record ZplEdit(int Offset, int Length, string Text);

internal sealed record ZplChoice(string Value, string Label);

internal sealed record ZplParameter(string Name, Func<string, bool> IsValid,
    decimal Minimum = 0, decimal Maximum = 0, decimal Increment = 0, ZplChoice[]? Choices = null)
{
    public static ZplParameter Integer(string name, int min, int max) =>
        new(name, value => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number)
            && number >= min && number <= max, min, max, 1);

    public static ZplParameter Choice(string name, params string[] options)
    {
        var choices = options.Select(option => new ZplChoice(option[..1], option[2..])).ToArray();
        return new(name, value => choices.Any(choice => choice.Value.Equals(value, StringComparison.OrdinalIgnoreCase)),
            Choices: choices);
    }

    public static ZplParameter YesNo(string name) => Choice(name, "Y Yes", "N No");

    public static readonly ZplParameter Data = new("Field data (ZPL)", value => value.IndexOfAny(['^', '~', '\r', '\n']) < 0);
}

internal static class ZplProperties
{
    public static readonly ZplParameter X = ZplParameter.Integer("X position (dots)", 0, 32000);
    public static readonly ZplParameter Y = ZplParameter.Integer("Y position (dots)", 0, 32000);

    private static readonly ZplParameter Rotation = ZplParameter.Choice("Rotation", "N 0°", "R 90°", "I 180°", "B 270°");
    private static readonly ZplParameter Color = ZplParameter.Choice("Color", "B Black", "W White");
    private static readonly ZplParameter Width = ZplParameter.Integer("Width (dots)", 1, 30000);
    private static readonly ZplParameter Height = ZplParameter.Integer("Height (dots)", 1, 30000);
    private static readonly ZplParameter Stroke = ZplParameter.Integer("Stroke (dots)", 1, 30000);
    private static readonly ZplParameter HumanReadable = ZplParameter.YesNo("Readable text");
    private static readonly ZplParameter TextAbove = ZplParameter.YesNo("Text above bars");

    public static ZplParameter[] ForCommand(string code) => code switch
    {
        "^PW" => [Width],
        "^LL" => [Height],
        "^LH" => [ZplParameter.Integer("Home X (dots)", 0, 32000), ZplParameter.Integer("Home Y (dots)", 0, 32000)],
        "^PQ" => [ZplParameter.Integer("Print quantity", 1, 99999999)],
        "^FD" => [ZplParameter.Data],
        "^GB" => [ZplParameter.Integer("Width (0 for vertical line)", 0, 32000),
            ZplParameter.Integer("Height (0 for horizontal line)", 0, 32000), Stroke, Color,
            ZplParameter.Integer("Corner rounding (0–8)", 0, 8)],
        "^FB" => [ZplParameter.Integer("Block width (dots)", 0, 32000),
            ZplParameter.Integer("Maximum lines", 1, 9999),
            ZplParameter.Integer("Line spacing adjustment (dots)", -9999, 9999),
            ZplParameter.Choice("Alignment", "L Left", "C Center", "R Right", "J Justify")],
        "^GC" => [ZplParameter.Integer("Diameter (dots)", 1, 30000), Stroke, Color],
        "^GE" => [Width, Height, Stroke, Color],
        "^BC" => [Rotation, Height, HumanReadable, TextAbove, ZplParameter.YesNo("UCC check digit")],
        "^B3" => [Rotation, ZplParameter.YesNo("Check digit"), Height, HumanReadable, TextAbove],
        "^BQ" => [Rotation, ZplParameter.Choice("QR model", "1 Model 1", "2 Model 2"), ZplParameter.Integer("Magnification (1–10)", 1, 10)],
        "^BY" => [ZplParameter.Integer("Module width (dots)", 1, 10),
            new("Wide-to-narrow ratio (2.0–3.0)", value =>
                decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal ratio)
                && ratio >= 2m && ratio <= 3m, 2, 3, 0.1m), Height],
        _ when IsFont(code) => [Rotation, ZplParameter.Integer("Font height (dots)", 1, 3000),
            ZplParameter.Integer("Font width (dots)", 1, 3000)],
        _ => []
    };

    public static bool IsFont(string code) => code.Length == 3 && code.StartsWith("^A", StringComparison.Ordinal);

    public static string MergeArguments(ZplCommand? command, string code, IReadOnlyList<string?> changes)
    {
        if (code == "^FD")
            return changes[0] ?? command?.Arguments ?? "";

        var parts = command?.Arguments.Split(',').ToList() ?? [];
        int lastChanged = changes.Count - 1;
        while (lastChanged >= 0 && changes[lastChanged] is null)
            lastChanged--;

        while (parts.Count <= lastChanged)
            parts.Add("");

        for (int i = 0; i <= lastChanged; i++)
        {
            if (changes[i] is { } value)
                parts[i] = value;
        }

        return string.Join(",", parts);
    }
}


