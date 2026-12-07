using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace ThermalCanvas;

public partial class MainWindow
{
    private readonly DispatcherTimer connectionMonitor = new() { Interval = TimeSpan.FromSeconds(1) };
    private TcpClient? directConnection;
    private bool networkBusy;
    private IpAddressHistory? ipAddressHistory;
    private string? currentConnectionAddress;
    private int currentConnectionPort;

    private IPEndPoint? ReadPrinterEndpoint()
    {
        // Get endpoint from selected connection
        string? selected = SavedConnections.SelectedItem as string;
        if (string.IsNullOrEmpty(selected))
        {
            SetConnectionStatus("No connection selected", (Brush)FindResource("ErrorBrush"));
            Status.Text = "Select a connection or add a new one.";
            return null;
        }

        if (!AddressHistoryViewModel.TryParseEntry(selected, out string ip, out int port))
        {
            SetConnectionStatus("Invalid connection format", (Brush)FindResource("ErrorBrush"));
            Status.Text = "The selected connection has an invalid format.";
            return null;
        }

        if (!IPAddress.TryParse(ip, out IPAddress? address))
        {
            SetConnectionStatus("Invalid IP address", (Brush)FindResource("ErrorBrush"));
            Status.Text = "The selected connection has an invalid IP address.";
            return null;
        }

        return new IPEndPoint(address, port);
    }

    private void AddNewConnection(object sender, RoutedEventArgs e)
    {
        var dialog = new AddDirectIpDialog();
        if (dialog.ShowDialog() == true)
        {
            // Add to history
            if (ipAddressHistory != null)
            {
                ipAddressHistory.AddEntry(dialog.IpAddress!, dialog.Port);
            }

            // Update ViewModel
            if (addressHistoryViewModel != null)
            {
                addressHistoryViewModel.AddAddress(dialog.IpAddress!, dialog.Port);
                SavedConnections.SelectedItem = $"{dialog.IpAddress}:{dialog.Port}";
            }

            Status.Text = $"Added connection {dialog.IpAddress}:{dialog.Port}";
        }
    }

    private void EditConnection(object sender, RoutedEventArgs e)
    {
        string? selected = SavedConnections.SelectedItem as string;
        if (string.IsNullOrEmpty(selected))
            return;

        if (!AddressHistoryViewModel.TryParseEntry(selected, out string ip, out int port))
            return;

        var dialog = new AddDirectIpDialog(ip, port, isEdit: true);
        if (dialog.ShowDialog() == true)
        {
            // Remove old entry
            if (addressHistoryViewModel != null && ipAddressHistory != null)
            {
                addressHistoryViewModel.Addresses.Remove(selected);

                // Add updated entry
                ipAddressHistory.AddEntry(dialog.IpAddress!, dialog.Port);
                addressHistoryViewModel.AddAddress(dialog.IpAddress!, dialog.Port);
                SavedConnections.SelectedItem = $"{dialog.IpAddress}:{dialog.Port}";
            }

            Status.Text = $"Updated connection to {dialog.IpAddress}:{dialog.Port}";
        }
    }

    private void ConnectionSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        string? selected = SavedConnections.SelectedItem as string;
        if (!string.IsNullOrEmpty(selected) && AddressHistoryViewModel.TryParseEntry(selected, out string ip, out int port))
        {
            currentConnectionAddress = ip;
            currentConnectionPort = port;
            EditConnectionButton.IsEnabled = true;
        }
        else
        {
            EditConnectionButton.IsEnabled = false;
        }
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
        SavedConnections.IsEnabled = !networkBusy && directConnection is null;
        PrintMode.IsEnabled = ConnectButton.IsEnabled = !networkBusy;
        ConnectButton.Content = directConnection is null ? "Connect" : "Disconnect";
    }
}

