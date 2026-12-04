using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ThermalCanvas;

internal static class LabelPdf
{
    public static void Write(Stream output, IReadOnlyList<ZplLabel> labels, int dpi)
    {
        if (labels.Count == 0)
            throw new InvalidOperationException("Add a complete label before saving a PDF.");

        string Number(double value) => value.ToString("0.####", CultureInfo.InvariantCulture);
        void Text(string value) => output.Write(Encoding.ASCII.GetBytes(value));
        var offsets = new long[3 + labels.Count * 3];

        void StartObject(int id)
        {
            offsets[id] = output.Position;
            Text(FormattableString.Invariant($"{id} 0 obj\n"));
        }

        void Object(int id, string value)
        {
            StartObject(id);
            Text(value + "\nendobj\n");
        }

        void DataObject(int id, string fields, Stream data)
        {
            StartObject(id);
            Text(FormattableString.Invariant($"<< {fields}/Length {data.Length} >>\nstream\n"));
            data.CopyTo(output);
            Text("\nendstream\nendobj\n");
        }

        Text("%PDF-1.4\n%");
        output.Write(new byte[] { 0xE2, 0xE3, 0xCF, 0xD3, 0x0A });
        Object(1, "<< /Type /Catalog /Pages 2 0 R >>");
        string pageReferences = string.Join(" ", Enumerable.Range(0, labels.Count)
            .Select(index => FormattableString.Invariant($"{3 + index * 3} 0 R")));
        Object(2, FormattableString.Invariant($"<< /Type /Pages /Kids [{pageReferences}] /Count {labels.Count} >>"));

        var paper = new Canvas { Background = Brushes.White, ClipToBounds = true };
        var emptyValues = new Dictionary<string, string>();
        for (int index = 0; index < labels.Count; index++)
        {
            string omitted = LabelPreview.Draw(paper, labels[index].Commands, 4 * dpi, 2 * dpi, emptyValues);
            if (omitted.Length > 0)
                throw new InvalidOperationException($"Label {index + 1} contains commands or data the PDF renderer cannot draw.{omitted}");

            int width = (int)paper.Width;
            int height = (int)paper.Height;
            if ((long)width * height > 16_000_000)
                throw new InvalidOperationException($"Label {index + 1} is too large for PDF rendering.");

            paper.Measure(new Size(width, height));
            paper.Arrange(new Rect(0, 0, width, height));
            paper.UpdateLayout();
            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(paper);
            var gray = new FormatConvertedBitmap(bitmap, PixelFormats.Gray8, null, 0);
            byte[] pixels = new byte[width * height];
            gray.CopyPixels(pixels, width, 0);

            int page = 3 + index * 3;
            string widthPoints = Number(width * 72.0 / dpi);
            string heightPoints = Number(height * 72.0 / dpi);
            Object(page, FormattableString.Invariant(
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {widthPoints} {heightPoints}] /Resources << /XObject << /Label {page + 2} 0 R >> >> /Contents {page + 1} 0 R >>"));

            using var content = new MemoryStream(Encoding.ASCII.GetBytes($"q\n{widthPoints} 0 0 {heightPoints} 0 0 cm\n/Label Do\nQ\n"));
            DataObject(page + 1, "", content);
            using var compressed = new MemoryStream();
            using (var zip = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
                zip.Write(pixels);
            compressed.Position = 0;
            DataObject(page + 2, FormattableString.Invariant(
                $"/Type /XObject /Subtype /Image /Width {width} /Height {height} /ColorSpace /DeviceGray /BitsPerComponent 8 /Filter /FlateDecode /Interpolate false "), compressed);
        }

        long xref = output.Position;
        Text(FormattableString.Invariant($"xref\n0 {offsets.Length}\n0000000000 65535 f \n"));
        foreach (long offset in offsets.Skip(1))
            Text(FormattableString.Invariant($"{offset:D10} 00000 n \n"));
        Text(FormattableString.Invariant($"trailer\n<< /Size {offsets.Length} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n"));
    }
}
