using System;
using System.ComponentModel;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace ThermalCanvas;

internal static class Printer
{
    public static async Task<TcpClient> ConnectDirectAsync(IPEndPoint endpoint)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var client = new TcpClient(endpoint.AddressFamily);
        try
        {
            await client.ConnectAsync(endpoint.Address, endpoint.Port, timeout.Token);
            return client;
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            client.Dispose();
            throw new TimeoutException("The printer connection timed out.");
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    public static async Task SendDirectAsync(TcpClient client, byte[] data)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            await client.GetStream().WriteAsync(data, timeout.Token);
            // End the raw-print job with EOF. Some printers wait for it before printing.
            client.Client.Shutdown(SocketShutdown.Send);
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            throw new TimeoutException("The printer write timed out.");
        }
    }

    public static void SendToQueue(string name, string title, byte[] data)
    {
        if (!OpenPrinter(name, out IntPtr handle, IntPtr.Zero))
            throw new Win32Exception();

        try
        {
            var document = new DocumentInfo { Name = title, DataType = "RAW" };
            if (StartDocPrinter(handle, 1, ref document) == 0)
                throw new Win32Exception();

            bool submitted = false;
            try
            {
                if (!StartPagePrinter(handle))
                    throw new Win32Exception();
                if (!WritePrinter(handle, data, data.Length, out int written))
                    throw new Win32Exception();
                if (written != data.Length)
                    throw new InvalidOperationException("The spooler accepted only part of the job.");
                if (!EndPagePrinter(handle) || !EndDocPrinter(handle))
                    throw new Win32Exception();
                submitted = true;
            }
            finally
            {
                if (!submitted)
                    AbortPrinter(handle);
            }
        }
        finally
        {
            ClosePrinter(handle);
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DocumentInfo
    {
        public string Name;
        public string? OutputFile;
        public string DataType;
    }

    [DllImport("winspool.drv", EntryPoint = "OpenPrinterW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern bool OpenPrinter(string name, out IntPtr printer, IntPtr defaults);

    [DllImport("winspool.drv", EntryPoint = "StartDocPrinterW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern uint StartDocPrinter(IntPtr printer, uint level, ref DocumentInfo document);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool StartPagePrinter(IntPtr printer);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool WritePrinter(IntPtr printer, byte[] data, int length, out int written);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool EndPagePrinter(IntPtr printer);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool EndDocPrinter(IntPtr printer);

    [DllImport("winspool.drv")]
    private static extern bool AbortPrinter(IntPtr printer);

    [DllImport("winspool.drv")]
    private static extern bool ClosePrinter(IntPtr printer);
}

