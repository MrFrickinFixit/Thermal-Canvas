using System;
using System.Windows;

namespace ThermalCanvas;

public partial class MainWindow
{
    private WindowState lastVisibleState;

    private void InitializeWorkspace()
    {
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
        Address.Text = layout.PrinterAddress ?? "";
        Port.Text = layout.PrinterPort ?? "9100";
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

        return new(bounds.Left, bounds.Top, bounds.Width, bounds.Height,
            lastVisibleState == WindowState.Maximized, SourcePane.Width.Value, PreviewPane.Width.Value,
            InspectorPane.Width.Value, Zoom.Value, InspectorTabs.SelectedIndex)
        {
            UseDirectIp = PrintMode.SelectedIndex == 1,
            PrintToFile = PrintMode.SelectedIndex == 2,
            PrinterAddress = Address.Text.Trim(),
            PrinterPort = Port.Text.Trim(),
            PrinterQueue = preferredQueue,
            AutoFitPreview = autoFitPreview,
            ShowCommandRail = CommandRail.Visibility == Visibility.Visible
        };
    }
}
