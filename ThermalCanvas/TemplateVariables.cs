using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace ThermalCanvas;

internal static class TemplateVariables
{
    private const string NamePattern = @"[A-Za-z_][A-Za-z0-9_.-]*";
    private static readonly Regex Placeholders = new(@"\{\{\s*(" + NamePattern + @")\s*\}\}", RegexOptions.CultureInvariant);
    private static readonly Regex ValidName = new(@"\A" + NamePattern + @"\z", RegexOptions.CultureInvariant);

    public static bool IsName(string value) => ValidName.IsMatch(value);

    public static bool IsValue(string value) => !value.Any(character => character is '^' or '~' || char.IsControl(character));

    public static string[] Find(IEnumerable<ZplLabel> labels) =>
        FieldData(labels).SelectMany(field => NamesInField(field.Arguments)).Distinct(StringComparer.Ordinal).ToArray();

    public static IEnumerable<string> NamesInField(string arguments) =>
        Placeholders.Matches(arguments).Select(match => match.Groups[1].Value);

    public static string Substitute(string data, IReadOnlyDictionary<string, string> values) =>
        Placeholders.Replace(data, match =>
        {
            return values.TryGetValue(match.Groups[1].Value, out string? value) && !string.IsNullOrWhiteSpace(value) && IsValue(value)
                ? value : match.Value;
        });

    public static string ExpandDocument(string source, IEnumerable<ZplLabel> labels, IReadOnlyDictionary<string, string> values)
    {
        var expanded = new StringBuilder(source.Length);
        int offset = 0;
        foreach (ZplCommand field in FieldData(labels))
        {
            expanded.Append(source, offset, field.Offset - offset);
            expanded.Append(Substitute(field.Arguments, values));
            offset = field.Offset + field.Length;
        }

        expanded.Append(source, offset, source.Length - offset);
        return expanded.ToString();
    }

    private static IEnumerable<ZplCommand> FieldData(IEnumerable<ZplLabel> labels) =>
        labels.SelectMany(label => label.Commands).Where(command => command.Code == "^FD");
}

