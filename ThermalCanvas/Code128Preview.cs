using System;
using System.Collections.Generic;
using System.Windows;
using System.Linq;

namespace ThermalCanvas;

internal static class Code128Preview
{
    // ISO/IEC 15417 symbol patterns, indexed by codeword. Widths alternate bar and space.
    private static readonly string[] Patterns = ("""
        212222 222122 222221 121223 121322 131222 122213 122312 132212 221213
        221312 231212 112232 122132 122231 113222 123122 123221 223211 221132
        221231 213212 223112 312131 311222 321122 321221 312212 322112 322211
        212123 212321 232121 111323 131123 131321 112313 132113 132311 211313
        231113 231311 112133 112331 132131 113123 113321 133121 313121 211331
        231131 213113 213311 213131 311123 311321 331121 312113 312311 332111
        314111 221411 431111 111224 111422 121124 121421 141122 141221 112214
        112412 122114 122411 142112 142211 241211 221114 413111 241112 134111
        111242 121142 121241 114212 124112 124211 411212 421112 421211 212141
        214121 412121 111143 111341 131141 114113 114311 411113 411311 113141
        114131 311141 411131 211412 211214 211232 2331112
        """).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    public static FrameworkElement? Draw(string data, ZplCommand command, int module, int height)
    {
        if (!TryEncode(data, command.Part(5), out List<int> words) || command.Part(4).Equals("Y", StringComparison.OrdinalIgnoreCase))
            return null;

        var widths = words.SelectMany(word => Patterns[word].Select(width => (width - '0') * module));
        string caption = command.Part(2).Equals("N", StringComparison.OrdinalIgnoreCase) ? "" : data;
        return BarcodePreview.Draw(widths, height, caption, command.Part(3).Equals("Y", StringComparison.OrdinalIgnoreCase));
    }

    internal static bool TryEncode(string data, string mode, out List<int> words)
    {
        words = [];
        bool automatic = mode.Equals("A", StringComparison.OrdinalIgnoreCase);
        if ((!automatic && mode.Length > 0 && !mode.Equals("N", StringComparison.OrdinalIgnoreCase)) ||
            data.Length is 0 or > 2048)
            return false;

        foreach (char character in data)
        {
            if (character is < ' ' or > '~' or '>')
                return false;
        }

        int initialDigits = DigitRun(data, 0);
        bool subsetC = automatic && initialDigits >= 4;
        words.Add(subsetC ? 105 : 104);
        int position = 0;
        while (position < data.Length)
        {
            int digits = automatic ? DigitRun(data, position) : 0;
            if (subsetC && digits < 2)
            {
                words.Add(100);
                subsetC = false;
            }
            else if (!subsetC && digits >= 4)
            {
                // Encode an odd leading digit in subset B before switching to pairs.
                if (digits % 2 != 0)
                    words.Add(data[position++] - ' ');
                words.Add(99);
                subsetC = true;
            }

            if (subsetC)
            {
                words.Add((data[position] - '0') * 10 + data[position + 1] - '0');
                position += 2;
            }
            else
            {
                words.Add(data[position++] - ' ');
            }
        }

        int checksum = words[0];
        for (int index = 1; index < words.Count; index++)
            checksum += index * words[index];
        words.Add(checksum % 103);
        words.Add(106);
        return true;
    }

    private static int DigitRun(string data, int start)
    {
        int end = start;
        while (end < data.Length && char.IsAsciiDigit(data[end]))
            end++;
        return end - start;
    }
}

