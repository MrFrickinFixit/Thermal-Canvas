using System;
using System.Windows;
using System.Windows.Controls;

namespace ThermalCanvas;

public partial class MainWindow
{
    private WindowState lastVisibleState;

    private void InitializeWorkspace()
    {
        // Load IP address history
        ipAddressHistory = IpAddressHistory.Read(IpAddressHistory.HistoryPath);

        if (WorkspaceLayout.Read(WorkspaceLayout.SettingsPath) is { } layout)
            RestoreWorkspace(layout);

        lastVisibleState = WindowState;
        StateChanged += (_, _) =>
        {
            if (WindowState != WindowState.Minimized)
                lastVisibleState = WindowState;
        };
    }

    private void RestoreWorkspace(WorkspaceLayout layout)
    {
        var desktop = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        if (double.IsFinite(layout.Left) && double.IsFinite(layout.Top) &&
            double.IsFinite(layout.Width) && double.IsFinite(layout.Height) && layout.Width > 0 && layout.Height > 0)
        {
            var saved = new Rect(layout.Left, layout.Top, layout.Width, layout.Height);
            Rect visibleTitle = Rect.Intersect(desktop, new Rect(saved.Left, saved.Top, saved.Width, 38));
            Rect available = visibleTitle.Width >= 120 && visibleTitle.Height >= 20 ? desktop : SystemParameters.WorkArea;
            Width = Math.Clamp(saved.Width, MinWidth, Math.Max(MinWidth, available.Width));
            Height = Math.Clamp(saved.Height, MinHeight, Math.Max(MinHeight, available.Height));
            Left = Math.Clamp(saved.Left, available.Left, Math.Max(available.Left, available.Right - Width));
            Top = Math.Clamp(saved.Top, available.Top, Math.Max(available.Top, available.Bottom - Height));
        }

        if (IsPaneWeight(layout.Source) && IsPaneWeight(layout.Preview) && IsPaneWeight(layout.Inspector))
        {
            SourcePane.Width = new GridLength(layout.Source, GridUnitType.Star);
            PreviewPane.Width = new GridLength(layout.Preview, GridUnitType.Star);
            InspectorPane.Width = new GridLength(layout.Inspector, GridUnitType.Star);
        }

        if (double.IsFinite(layout.Zoom))
            Zoom.Value = Math.Clamp(layout.Zoom, Zoom.Minimum, Zoom.Maximum);
        autoFitPreview = layout.AutoFitPreview ?? false;
        CommandRail.Visibility = layout.ShowCommandRail == false ? Visibility.Collapsed : Visibility.Visible;
        if (layout.InspectorTab >= 0 && layout.InspectorTab < InspectorTabs.Items.Count)
            InspectorTabs.SelectedIndex = layout.InspectorTab;

        // Load IP address history into ViewModel
        if (addressHistoryViewModel != null && ipAddressHistory != null)
        {
            addressHistoryViewModel.LoadFromHistory(ipAddressHistory);
            System.Diagnostics.Debug.WriteLine($"Loaded {ipAddressHistory.Entries.Count} IP addresses into SavedConnections");

            // Select the last used connection if it exists in history
            if (!string.IsNullOrEmpty(layout.PrinterAddress) && !string.IsNullOrEmpty(layout.PrinterPort))
            {
                string lastConnection = $"{layout.PrinterAddress}:{layout.PrinterPort}";
                if (SavedConnections.Items.Contains(lastConnection))
                {
                    SavedConnections.SelectedItem = lastConnection;
                }
            }
        }

        preferredQueue = layout.PrinterQueue;
        PrintMode.SelectedIndex = layout.PrintToFile ? 2 : layout.UseDirectIp ? 1 : 0;
        if (layout.Maximized)
            WindowState = WindowState.Maximized;
    }

    private static bool IsPaneWeight(double weight) => double.IsFinite(weight) && weight > 0 && weight <= 100000;

    private WorkspaceLayout? CaptureWorkspace()
    {
        Rect bounds = RestoreBounds;
        if (bounds.IsEmpty || !double.IsFinite(bounds.Left) || !double.IsFinite(bounds.Top) ||
            !double.IsFinite(bounds.Width) || !double.IsFinite(bounds.Height))
            return null;

        // Get current selected connection IP and Port
        string printerAddress = "";
        string printerPort = "9100";

        string? selected = SavedConnections.SelectedItem as string;
        if (!string.IsNullOrEmpty(selected) && AddressHistoryViewModel.TryParseEntry(selected, out string ip, out int port))
        {
            printerAddress = ip;
            printerPort = port.ToString();
        }

        return new(bounds.Left, bounds.Top, bounds.Width, bounds.Height,
            lastVisibleState == WindowState.Maximized, SourcePane.Width.Value, PreviewPane.Width.Value,
            InspectorPane.Width.Value, Zoom.Value, InspectorTabs.SelectedIndex)
        {
            UseDirectIp = PrintMode.SelectedIndex == 1,
            PrintToFile = PrintMode.SelectedIndex == 2,
            PrinterAddress = printerAddress,
            PrinterPort = printerPort,
            PrinterQueue = preferredQueue,
            AutoFitPreview = autoFitPreview,
            ShowCommandRail = CommandRail.Visibility == Visibility.Visible
        };
    }
}
