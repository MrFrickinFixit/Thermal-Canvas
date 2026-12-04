using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace ThermalCanvas;

public partial class MainWindow
{
    private enum FileOutput { None, ChooseFormat, Pdf, Raw }

    private readonly Dictionary<string, FileOutput> queueFileOutputs = new(StringComparer.OrdinalIgnoreCase);

    private static FileOutput GetQueueFileOutput(string queue, string? driver = null, string? port = null)
    {
        if (queue.Equals("Microsoft Print to PDF", StringComparison.OrdinalIgnoreCase) ||
            queue.EndsWith(@"\Microsoft Print to PDF", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(driver, "Microsoft Print To PDF", StringComparison.OrdinalIgnoreCase))
            return FileOutput.Pdf;

        return string.Equals(port, "FILE:", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(port, "PORTPROMPT:", StringComparison.OrdinalIgnoreCase)
            ? FileOutput.Raw : FileOutput.None;
    }

    private FileOutput SelectedQueueFileOutput() => Queues.SelectedItem is string queue
        ? queueFileOutputs.GetValueOrDefault(queue, GetQueueFileOutput(queue))
        : FileOutput.None;

    private void RefreshPrintButtonText()
    {
        if (!ready)
            return;

        PrintButton.Content = PrintMode.SelectedIndex == 2 ? "Print to file"
            : PrintMode.SelectedIndex == 0 && SelectedQueueFileOutput() == FileOutput.Pdf ? "Save PDF"
            : PrintMode.SelectedIndex == 0 && SelectedQueueFileOutput() == FileOutput.Raw ? "Save print file"
            : "Print ZPL";
    }

    private async Task PrintToFileAsync(FileOutput output, string payload)
    {
        string name = Path.GetFileNameWithoutExtension(path) ?? "Untitled";
        var dialog = new SaveFileDialog
        {
            Title = output == FileOutput.Pdf ? "Save printed label as PDF" : "Save print output",
            FileName = name,
            DefaultExt = output == FileOutput.Raw ? ".prn" : ".pdf",
            Filter = output switch
            {
                FileOutput.Pdf => "PDF files (*.pdf)|*.pdf",
                FileOutput.Raw => "Printer files (*.prn)|*.prn|ZPL files (*.zpl)|*.zpl",
                _ => "PDF files (*.pdf)|*.pdf|ZPL files (*.zpl)|*.zpl|Printer files (*.prn)|*.prn"
            }
        };
        if (dialog.ShowDialog(this) != true)
            return;

        string destination = dialog.FileName;
        string extension = Path.GetExtension(destination);
        bool pdf = extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase);
        bool raw = extension.Equals(".prn", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".zpl", StringComparison.OrdinalIgnoreCase);
        if ((!pdf && !raw) || (pdf && output == FileOutput.Raw) || (raw && output == FileOutput.Pdf))
        {
            Status.Text = "Use an extension listed in the Save dialog for this output.";
            return;
        }

        Status.Text = "Saving " + Path.GetFileName(destination) + "…";
        if (pdf)
        {
            int dpi = CurrentDpi;
            var labels = Zpl.ReadLabels(payload);
            await RunPdfExportAsync(() => WritePrintFile(destination, stream => LabelPdf.Write(stream, labels, dpi)));
        }
        else
        {
            byte[] bytes = encoding.GetBytes(payload);
            await Task.Run(() => WritePrintFile(destination, stream => stream.Write(bytes)));
        }
        Status.Text = "Saved " + Path.GetFileName(destination) + ".";
    }

    private static Task RunPdfExportAsync(Action work)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                work();
                completion.SetResult();
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true, Name = "Thermal Canvas PDF renderer" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }

    private static void WritePrintFile(string destination, Action<Stream> writer)
    {
        string temporary = Path.Combine(Path.GetDirectoryName(destination)!, "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                writer(stream);
            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary))
            {
                try { File.Delete(temporary); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
            }
        }
    }
}
