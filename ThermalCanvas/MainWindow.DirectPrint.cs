using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace ThermalCanvas;

public partial class MainWindow
{
    private readonly DispatcherTimer connectionMonitor = new() { Interval = TimeSpan.FromSeconds(1) };
    private TcpClient? directConnection;
    private bool networkBusy;

    private IPEndPoint? ReadPrinterEndpoint()
    {
        if (IPAddress.TryParse(Address.Text.Trim(), out IPAddress? address) &&
            int.TryParse(Port.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int port) && port is >= 1 and <= 65535)
            return new IPEndPoint(address, port);

        SetConnectionStatus("Invalid address or port", (Brush)FindResource("ErrorBrush"));
        Status.Text = "Enter a valid IP address and TCP port.";
        return null;
    }

    private async void ToggleDirectConnection(object sender, RoutedEventArgs e)
    {
        if (networkBusy)
            return;

        if (directConnection is not null)
        {
            DisconnectDirect();
            return;
        }

        if (ReadPrinterEndpoint() is not { } endpoint)
            return;

        SetNetworkBusy(true);
        PrintButton.IsEnabled = false;
        SetConnectionStatus("Connecting…", (Brush)FindResource("AccentBrush"));
        try
        {
            directConnection = await Printer.ConnectDirectAsync(endpoint);
            SetConnectionStatus("Connected", (Brush)FindResource("SuccessBrush"));
            Status.Text = $"Connected to {endpoint}.";
            connectionMonitor.Start();
        }
        catch (Exception error) when (error is SocketException or TimeoutException)
        {
            DisconnectDirect("Connection failed", (Brush)FindResource("ErrorBrush"));
            Status.Text = $"Could not connect to {endpoint}. {error.Message}";
        }
        finally
        {
            SetNetworkBusy(false);
            PrintButton.IsEnabled = true;
        }
    }

    private async Task PrintDirectAsync(byte[] bytes)
    {
        if (ReadPrinterEndpoint() is not { } endpoint)
            return;

        SetNetworkBusy(true);
        connectionMonitor.Stop();
        try
        {
            if (directConnection is null)
            {
                SetConnectionStatus("Connecting…", (Brush)FindResource("AccentBrush"));
                directConnection = await Printer.ConnectDirectAsync(endpoint);
            }

            SetConnectionStatus("Sending…", (Brush)FindResource("AccentBrush"));
            Status.Text = $"Sending ZPL to {endpoint}…";
            await Printer.SendDirectAsync(directConnection, bytes);
            DisconnectDirect("Sent · Disconnected");
            Status.Text = $"Sent ZPL to {endpoint}. The job connection is closed.";
        }
        catch (Exception error) when (error is SocketException or IOException or TimeoutException or InvalidOperationException)
        {
            DisconnectDirect("Send failed", (Brush)FindResource("ErrorBrush"));
            Status.Text = $"Could not send ZPL to {endpoint}. {error.Message}";
        }
        finally
        {
            SetNetworkBusy(false);
        }
    }

    private void CheckDirectConnection(object? sender, EventArgs e)
    {
        if (directConnection is null || networkBusy)
            return;

        try
        {
            Socket socket = directConnection.Client;
            if (!socket.Poll(0, SelectMode.SelectError) &&
                (!socket.Poll(0, SelectMode.SelectRead) || socket.Available > 0))
                return;
        }
        catch (SocketException)
        {
            // A reset is equivalent to a closed connection for the status display.
        }

        DisconnectDirect("Connection closed by printer");
    }

    private void DisconnectDirect(string status = "Disconnected", Brush? color = null)
    {
        connectionMonitor.Stop();
        directConnection?.Dispose();
        directConnection = null;
        SetConnectionStatus(status, color ?? Brushes.SlateGray);
        UpdateConnectionControls();
    }

    private void SetNetworkBusy(bool value)
    {
        networkBusy = value;
        UpdateConnectionControls();
    }

    private void SetConnectionStatus(string message, Brush foreground)
    {
        ConnectionStatus.Text = message;
        ConnectionStatus.Foreground = foreground;
    }

    private void UpdateConnectionControls()
    {
        Address.IsEnabled = Port.IsEnabled = !networkBusy && directConnection is null;
        PrintMode.IsEnabled = ConnectButton.IsEnabled = !networkBusy;
        ConnectButton.Content = directConnection is null ? "Connect" : "Disconnect";
    }
}

