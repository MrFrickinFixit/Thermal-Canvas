using System;
using System.Globalization;
using System.IO;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ThermalCanvas;

internal sealed record RasterGraphic(int RowBytes, int Height, byte[] Data)
{
    public int Width => RowBytes * 8;
    public string Command => FormattableString.Invariant($"^GFA,{Data.Length},{Data.Length},{RowBytes},{Convert.ToHexString(Data)}");

    public static RasterGraphic Import(string path, int maxWidth, int maxHeight)
    {
        using var stream = File.OpenRead(path);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnDemand);
        BitmapSource source = decoder.Frames[0];
        double scale = Math.Min(1, Math.Min((double)maxWidth / source.PixelWidth, (double)maxHeight / source.PixelHeight));
        if (scale < 1)
            source = new TransformedBitmap(source, new ScaleTransform(scale, scale));
        return FromBitmap(source);
    }

    internal static RasterGraphic FromBitmap(BitmapSource source)
    {
        var pixels = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        int width = pixels.PixelWidth;
        int height = pixels.PixelHeight;
        var rgba = new byte[width * height * 4];
        pixels.CopyPixels(rgba, width * 4, 0);
        int stride = (width + 7) / 8;
        var packed = new byte[stride * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int offset = (y * width + x) * 4;
                int alpha = rgba[offset + 3];
                int gray = (29 * rgba[offset] + 150 * rgba[offset + 1] + 77 * rgba[offset + 2]) / 256;
                if ((gray * alpha + 255 * (255 - alpha)) / 255 < 128)
                    packed[y * stride + x / 8] |= (byte)(128 >> (x % 8));
            }
        }
        return new(stride, height, packed);
    }

    public static RasterGraphic? Read(ZplCommand command)
    {
        if (!command.Part(0).Equals("A", StringComparison.OrdinalIgnoreCase))
            return null;

        int bytes = command.Number(2);
        int stride = command.Number(3);
        if (bytes is < 1 or > 2_000_000 || stride is < 1 or > 4000 || bytes % stride != 0)
            return null;

        string hex = command.Part(4);
        if (hex.Length != bytes * 2)
            return null;

        try { return new(stride, bytes / stride, Convert.FromHexString(hex)); }
        catch (FormatException) { return null; }
    }

    public Image Draw() => new()
    {
        Source = BitmapSource.Create(Width, Height, 96, 96, PixelFormats.Indexed1,
            new BitmapPalette([Colors.Transparent, Colors.Black]), Data, RowBytes),
        Width = Width,
        Height = Height,
        Stretch = Stretch.Fill
    };

    public RasterGraphic Resize(int width, int height)
    {
        int stride = (width + 7) / 8;
        var output = new byte[stride * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int srcX = x * Width / width;
                int srcY = y * Height / height;
                if ((Data[srcY * RowBytes + srcX / 8] & (128 >> (srcX % 8))) != 0)
                    output[y * stride + x / 8] |= (byte)(128 >> (x % 8));
            }
        }
        return new(stride, height, output);
    }
}
