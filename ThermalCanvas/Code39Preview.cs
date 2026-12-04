using System;
using System.Collections.Generic;
using System.Windows;

namespace ThermalCanvas;

internal static class Code39Preview
{
    private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%*";

    // One bit per element, from the leading bar to the trailing bar. A set bit marks a wide element.
    private static readonly int[] WideElements =
    [
        0x034, 0x121, 0x061, 0x160, 0x031, 0x130, 0x070, 0x025, 0x124, 0x064,
        0x109, 0x049, 0x148, 0x019, 0x118, 0x058, 0x00D, 0x10C, 0x04C, 0x01C,
        0x103, 0x043, 0x142, 0x013, 0x112, 0x052, 0x007, 0x106, 0x046, 0x016,
        0x181, 0x0C1, 0x1C0, 0x091, 0x190, 0x0D0, 0x085, 0x184, 0x0C4, 0x0A8,
        0x0A2, 0x08A, 0x02A, 0x094
    ];

    public static FrameworkElement? Draw(string data, ZplCommand command, int module, double ratio, int height)
    {
        if (data.Length is 0 or > 2048 || data.StartsWith("+$", StringComparison.Ordinal) ||
            data.StartsWith("-$", StringComparison.Ordinal))
            return null;

        int checksum = 0;
        foreach (char symbol in data)
        {
            int value = Alphabet.IndexOf(symbol, StringComparison.Ordinal);
            if (value < 0 || symbol == '*')
                return null;
            checksum += value;
        }

        bool checkDigit = command.Part(1).Equals("Y", StringComparison.OrdinalIgnoreCase);
        string encoded = "*" + data + (checkDigit ? Alphabet[checksum % 43].ToString() : "") + "*";
        int wide = (int)Math.Round(module * ratio, MidpointRounding.AwayFromZero);
        var widths = new List<int>(encoded.Length * 10);
        foreach (char symbol in encoded)
        {
            int pattern = WideElements[Alphabet.IndexOf(symbol, StringComparison.Ordinal)];
            if (widths.Count > 0)
                widths.Add(module);
            for (int bit = 8; bit >= 0; bit--)
                widths.Add((pattern & (1 << bit)) == 0 ? module : wide);
        }

        string caption = command.Part(3).Equals("N", StringComparison.OrdinalIgnoreCase) ? "" : encoded;
        return BarcodePreview.Draw(widths, height, caption, command.Part(4).Equals("Y", StringComparison.OrdinalIgnoreCase));
    }
}
