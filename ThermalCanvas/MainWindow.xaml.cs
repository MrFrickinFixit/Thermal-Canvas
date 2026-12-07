using Microsoft.Win32;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Printing;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace ThermalCanvas;

public partial class MainWindow : Window
{
    private const string Sample = """
        ^XA
        ^CI28
        ^FO34,30^A0N,53,48^FDThermal Canvas^FS
        ^FO36,101^GB740,3,3^FS
        ^FO36,128^A0N,32,29^FDStock label / TC-1042^FS
        ^FO36,193^BY2^BCN,100,Y,N,N^FDTC-1042^FS
        ^XZ
        """;

    private static readonly UTF8Encoding Utf8 = new(false, true);
    private readonly DispatcherTimer previewTimer = new() { Interval = TimeSpan.FromMilliseconds(160) };
    private string? path;
    private string savedSource = "";
    private Encoding encoding = Utf8;
    private int page;
    private bool ready;
    private FrameworkElement? draggedElement;
    private ZplField? draggedField;
    private string? dragSource;
    private Point dragStart;
    private Point fieldStart;
    private bool deferredPreview;
    private bool autoFitPreview = true;
    private bool applyingFit;
    private string? preferredQueue;
    private AddressHistoryViewModel? addressHistoryViewModel;

    public MainWindow()
    {
        InitializeComponent();
        string? version = typeof(MainWindow).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (version is not null)
            Title = $"Thermal Canvas {version.Split('+', 2)[0]}";
        CanvasTool.ItemsSource = new[] { "Select / move" }.Concat(LabelDesign.Tools).Append("Image / logo").ToArray();
        CanvasTool.SelectedIndex = 0;
        InitializeToolbox();
        InitializeGuides();
        InitializeSizeEditor();

        // Initialize address history ViewModel BEFORE InitializeWorkspace
        addressHistoryViewModel = new AddressHistoryViewModel();
        SavedConnections.ItemsSource = addressHistoryViewModel.Addresses;

        InitializeWorkspace();

        ready = true;
        previewTimer.Tick += (_, _) => { previewTimer.Stop(); RenderPreview(); };
        LoadDocument(Sample, null, Utf8);
        ChangePrintMode(this, null);
        connectionMonitor.Tick += CheckDirectConnection;
        Loaded += async (_, _) => await LoadQueuesAsync();
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Save, SaveLabel));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Open, OpenLabel));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.New, NewLabel));
    }

    private void LoadDocument(string source, string? filePath, Encoding fileEncoding)
    {
        ResetVariables();
        path = filePath;
        encoding = fileEncoding;
        savedSource = source;
        page = 0;
        displayedSize = null;
        renderedPage = -1;
        Editor.IsUndoEnabled = false;
        Editor.Text = source;
        Editor.IsUndoEnabled = true;
        UpdateFileName();
        RenderPreview();
    }

    private void UpdateFileName() =>
        FileName.Text = (Path.GetFileName(path) ?? "Untitled.zpl") + (Editor.Text != savedSource ? " *" : "");

    private void SourceChanged(object sender, TextChangedEventArgs e)
    {
        if (!ready)
            return;

        sourceHighlight?.SetRange(0, 0);
        UpdateFileName();
        PreviewSettingsChanged(sender, e);
    }

    private void PreviewSettingsChanged(object sender, RoutedEventArgs e)
    {
        if (!ready)
            return;

        if (ReferenceEquals(sender, Zoom))
        {
            if (applyingFit)
                return;
            autoFitPreview = false;
        }

        previewTimer.Stop();
        previewTimer.Start();
    }

    private void RenderPreview()
    {
        if (resizing)
            return;

        if (draggedElement is not null)
        {
            if (dragSource == Editor.Text && renderedPage == page)
            {
                deferredPreview = true;
                return;
            }
            Paper.ReleaseMouseCapture();
        }

        previewTimer.Stop();
        deferredPreview = false;

        var labels = Zpl.ReadLabels(Editor.Text);
        page = Math.Clamp(page, 0, Math.Max(0, labels.Count - 1));
        ZplLabel? label = labels.Count > 0 ? labels[page] : null;
        RefreshInspector(label);
        RefreshVariables(labels);
        PageCount.Text = labels.Count > 0 ? $"{page + 1} / {labels.Count}" : "0 labels";
        PreviousButton.IsEnabled = page > 0;
        NextButton.IsEnabled = page + 1 < labels.Count;

        int dpi = CurrentDpi;
        // Draw from the inspector's parsed label so rendered elements and fields share command references.
        string omitted = LabelPreview.Draw(Paper, currentLabel?.Commands ?? [], 4 * dpi, 2 * dpi, variableValues);
        if (autoFitPreview)
            UpdateFitZoom();
        Paper.LayoutTransform = new ScaleTransform(Zoom.Value / 100, Zoom.Value / 100);
        HorizontalRuler.InvalidateVisual();
        VerticalRuler.InvalidateVisual();
        UpdateSizeEditor();
        UpdateSelectionOutline();
        PreviewNote.Text = labels.Count == 0
            ? "Add a complete ^XA ... ^XZ label to preview it."
            : "Approximate preview." + omitted;
    }

    private void FitPreview(object sender, RoutedEventArgs e)
    {
        autoFitPreview = true;
        RenderPreview();
    }

    private void PreviewViewportChanged(object sender, SizeChangedEventArgs e)
    {
        if (autoFitPreview)
            PreviewSettingsChanged(sender, e);
    }

    private void UpdateFitZoom()
    {
        double width = PreviewScroll.ActualWidth - PreviewScroll.Padding.Left - PreviewScroll.Padding.Right - 4;
        double height = PreviewScroll.ActualHeight - PreviewScroll.Padding.Top - PreviewScroll.Padding.Bottom - 4;
        if (width <= 0 || height <= 0 || Paper.Width <= 0 || Paper.Height <= 0)
            return;

        applyingFit = true;
        try
        {
            Zoom.Value = 100 * Math.Min(width / Paper.Width, height / Paper.Height);
        }
        finally
        {
            applyingFit = false;
        }
    }

    private void ActualSize(object sender, RoutedEventArgs e)
    {
        autoFitPreview = false;
        Zoom.Value = 100;
    }

    private int CurrentDpi => int.Parse((string)((ComboBoxItem)Dpi.SelectedItem).Content, CultureInfo.InvariantCulture);

    private void EnsureCurrentPreview()
    {
        if (renderedSource != Editor.Text)
            RenderPreview();
    }

    private void PreviousLabel(object sender, RoutedEventArgs e) { page--; RenderPreview(); }
    private void NextLabel(object sender, RoutedEventArgs e) { page++; RenderPreview(); }

    private void InsertSnippet(object sender, RoutedEventArgs e)
    {
        string snippet = LabelDesign.Field(Math.Max(0, Snippets.SelectedIndex), 40, 40, CurrentDpi);
        var labels = Zpl.ReadLabels(Editor.Text);
        int closing = labels.Count == 0 ? -1 : labels[Math.Clamp(page, 0, labels.Count - 1)].End;
        if (closing < 0)
            Editor.AppendText($"\n^XA\n{snippet}\n^XZ\n");
        else
        {
            Editor.Select(closing, 0);
            Editor.SelectedText = snippet + Environment.NewLine;
            Editor.Select(closing, snippet.Length);
        }
        Editor.Focus();
    }

    private void BeginDrag(object sender, MouseButtonEventArgs e)
    {
        bool refresh = renderedSource != Editor.Text;
        EnsureCurrentPreview();
        if (refresh)
            Paper.UpdateLayout();

        Point pointer = e.GetPosition(Paper);
        if (CanvasTool.SelectedIndex > 0)
        {
            PlaceDesignField(pointer);
            e.Handled = true;
            return;
        }

        DependencyObject? hit = refresh ? Paper.InputHitTest(pointer) as DependencyObject : e.OriginalSource as DependencyObject;
        bool extending = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        if (FindPreviewField(hit, pointer, extending) is not { } visual)
            return;

        if (!extending && Paper.CaptureMouse())
        {
            draggedElement = visual;
            draggedField = SelectedField;
            dragSource = Editor.Text;
            dragStart = pointer;
            fieldStart = new Point(Canvas.GetLeft(visual), Canvas.GetTop(visual));
        }
        e.Handled = true;
    }

    private FrameworkElement? SelectPreviewField(DependencyObject? hit, Point pointer) =>
        FindPreviewField(hit, pointer, false);

    private FrameworkElement? FindPreviewField(DependencyObject? hit, Point pointer, bool extending)
    {
        FrameworkElement? visual = null;
        for (DependencyObject? item = hit; item is Visual && item != Paper; item = VisualTreeHelper.GetParent(item))
        {
            if (item is FrameworkElement { Tag: ZplCommand } found)
            {
                visual = found;
                break;
            }
        }

        // Give thin rules and text edges a small hit margin in screen units.
        if (visual is null)
        {
            double margin = 4 / (Zoom.Value / 100);
            Paper.UpdateLayout();
            visual = Paper.Children.OfType<FrameworkElement>().Reverse().FirstOrDefault(candidate =>
            {
                if (candidate.Tag is not ZplCommand || candidate.RenderSize.Width <= 0 || candidate.RenderSize.Height <= 0)
                    return false;
                Rect bounds = candidate.TransformToAncestor(Paper).TransformBounds(new Rect(candidate.RenderSize));
                bounds.Inflate(margin, margin);
                return bounds.Contains(pointer);
            });
        }

        Paper.Focus();
        if (visual?.Tag is not ZplCommand drawable)
        {
            SelectField(-1);
            sourceHighlight?.SetRange(0, 0);
            return null;
        }

        int index = fields.FindIndex(field => field.Drawable == drawable);
        if (index < 0)
            return null;

        InspectorTabs.SelectedItem = FieldTab;
        SelectCanvasField(index, extending);
        if (SelectedField is { } field)
            HighlightFieldSource(field);
        return visual;
    }

    private void MoveDrag(object sender, MouseEventArgs e)
    {
        Point pointer = e.GetPosition(Paper);
        PointerPosition.Text = FormattableString.Invariant($"X {pointer.X:0}  Y {pointer.Y:0}");
        if (draggedElement is null || draggedField is not { } field)
            return;

        Point position = DragPosition(field, pointer);
        Canvas.SetLeft(draggedElement, fieldStart.X + position.X - field.X);
        Canvas.SetTop(draggedElement, fieldStart.Y + position.Y - field.Y);
        UpdateSelectionOutline();
    }

    private void FinishDrag(object sender, MouseButtonEventArgs e)
    {
        if (draggedField is not { } field)
            return;

        Point pointer = e.GetPosition(Paper);
        Point position = DragPosition(field, pointer);
        bool changed = Editor.Text == dragSource && (pointer - dragStart).Length >= 2;
        Paper.ReleaseMouseCapture();
        if (changed)
            MoveField(field, position.X, position.Y);
    }

    private void CancelDrag(object sender, MouseEventArgs e)
    {
        if (draggedElement is not { } element)
            return;

        Canvas.SetLeft(element, fieldStart.X);
        Canvas.SetTop(element, fieldStart.Y);
        draggedElement = null;
        draggedField = null;
        dragSource = null;
        UpdateSelectionOutline();
        if (deferredPreview)
            PreviewSettingsChanged(sender, e);
    }

    private void NewLabel(object sender, RoutedEventArgs e)
    {
        if (ConfirmCloseDocument())
            LoadDocument("^XA\n^CI28\n^XZ\n", null, Utf8);
    }

    private const string FileFilter = "ZPL files (*.zpl;*.prn)|*.zpl;*.prn|All files (*.*)|*.*";

    private void OpenLabel(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = FileFilter };
        if (dialog.ShowDialog(this) != true || !ConfirmCloseDocument())
            return;

        try
        {
            byte[] bytes = File.ReadAllBytes(dialog.FileName);
            bool hasBom = bytes.AsSpan().StartsWith(new byte[] { 0xEF, 0xBB, 0xBF });
            string source;
            Encoding selectedEncoding = hasBom ? new UTF8Encoding(true, true) : Utf8;
            try { source = selectedEncoding.GetString(bytes, hasBom ? 3 : 0, bytes.Length - (hasBom ? 3 : 0)); }
            catch (DecoderFallbackException)
            {
                selectedEncoding = Encoding.GetEncoding(28591, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
                source = selectedEncoding.GetString(bytes);
            }
            LoadDocument(source, dialog.FileName, selectedEncoding);
            Status.Text = "Opened " + Path.GetFileName(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Status.Text = "Open failed. " + error.Message;
        }
    }

    private void SaveLabel(object sender, RoutedEventArgs e) => SaveDocument(false);
    private void SaveLabelAs(object sender, RoutedEventArgs e) => SaveDocument(true);

    private bool SaveDocument(bool saveAs)
    {
        string? destination = path;
        if (saveAs || destination is null)
        {
            var dialog = new SaveFileDialog { Filter = FileFilter, DefaultExt = ".zpl", FileName = Path.GetFileName(path) ?? "Untitled.zpl" };
            if (dialog.ShowDialog(this) != true)
                return false;
            destination = dialog.FileName;
        }

        try
        {
            // Encode first so an invalid character cannot truncate an existing file.
            byte[] bytes = encoding.GetPreamble().Concat(encoding.GetBytes(Editor.Text)).ToArray();
            File.WriteAllBytes(destination, bytes);
            path = destination;
            savedSource = Editor.Text;
            UpdateFileName();
            Status.Text = "Saved " + Path.GetFileName(path);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or EncoderFallbackException)
        {
            Status.Text = "Save failed. " + error.Message;
            return false;
        }
    }

    private bool ConfirmCloseDocument()
    {
        if (Editor.Text == savedSource)
            return true;

        return MessageBox.Show(this, "Save changes to this label?", "Thermal Canvas",
            MessageBoxButton.YesNoCancel, MessageBoxImage.Question) switch
        {
            MessageBoxResult.Yes => SaveDocument(false),
            MessageBoxResult.No => true,
            _ => false
        };
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        e.Cancel = networkBusy || !PrintButton.IsEnabled || !ConfirmCloseDocument();
        if (!e.Cancel)
        {
            DisconnectDirect();
            CaptureWorkspace()?.Write(WorkspaceLayout.SettingsPath);

            // Save IP address history
            if (ipAddressHistory != null)
            {
                ipAddressHistory.Write(IpAddressHistory.HistoryPath);
            }
        }
    }

    private void ChangePrintMode(object sender, SelectionChangedEventArgs? e)
    {
        if (!ready)
            return;

        bool direct = PrintMode.SelectedIndex == 1;
        QueueSettings.Visibility = PrintMode.SelectedIndex == 0 ? Visibility.Visible : Visibility.Collapsed;
        NetworkSettings.Visibility = direct ? Visibility.Visible : Visibility.Collapsed;
        if (!direct)
            DisconnectDirect();
        RefreshPrintButtonText();
    }

    private async void RefreshQueues(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        button.IsEnabled = false;
        try { await LoadQueuesAsync(); }
        finally { button.IsEnabled = true; }
    }

    private async Task LoadQueuesAsync()
    {
        try
        {
            var entries = await Task.Run(() =>
            {
                using var server = new LocalPrintServer();
                using var queues = server.GetPrintQueues([EnumeratedPrintQueueTypes.Local, EnumeratedPrintQueueTypes.Connections]);
                return queues.Select(queue =>
                {
                    using (queue)
                    {
                        string name = queue.FullName;
                        try { return (Name: name, Output: GetQueueFileOutput(name, queue.QueueDriver?.Name, queue.QueuePort?.Name)); }
                        catch (PrintSystemException) { return (Name: name, Output: GetQueueFileOutput(name)); }
                    }
                }).DistinctBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase).OrderBy(entry => entry.Name).ToArray();
            });
            queueFileOutputs.Clear();
            foreach (var entry in entries)
                queueFileOutputs[entry.Name] = entry.Output;
            string[] names = entries.Select(entry => entry.Name).ToArray();
            RestoreQueueSelection(names);
            RefreshPrintButtonText();
            if (names.Length == 0)
            {
                if (PrintMode.SelectedIndex == 0)
                    Status.Text = "Windows reported no print queues.";
            }
            else if (preferredQueue is not null && Queues.SelectedIndex < 0 && PrintMode.SelectedIndex == 0)
                Status.Text = $"Saved print queue is unavailable: {preferredQueue}";
        }
        catch (Exception error)
        {
            Status.Text = "Could not list Windows print queues. " + error.Message;
        }
    }

    private void RestoreQueueSelection(string[] names)
    {
        Queues.ItemsSource = names;
        Queues.SelectedIndex = preferredQueue is { } name
            ? Array.FindIndex(names, item => string.Equals(item, name, StringComparison.OrdinalIgnoreCase))
            : names.Length == 1 ? 0 : -1;
    }

    private void QueueSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Queues.SelectedItem is string name)
            preferredQueue = name;
        RefreshPrintButtonText();
    }

    private async void PrintLabel(object sender, RoutedEventArgs e)
    {
        string source = Editor.Text;
        var labels = Zpl.ReadLabels(source);
        if (labels.Count == 0)
        {
            Status.Text = "Add a complete ^XA ... ^XZ label before printing.";
            return;
        }

        if (!TryPreparePrint(source, labels, out string payload))
            return;

        PrintButton.IsEnabled = false;
        try
        {
            FileOutput fileOutput = PrintMode.SelectedIndex == 2 ? FileOutput.ChooseFormat
                : PrintMode.SelectedIndex == 0 ? SelectedQueueFileOutput() : FileOutput.None;
            if (fileOutput != FileOutput.None)
                await PrintToFileAsync(fileOutput, payload);
            else if (PrintMode.SelectedIndex == 1)
                await PrintDirectAsync(encoding.GetBytes(payload));
            else
            {
                if (Queues.SelectedItem is not string queue)
                {
                    Status.Text = "Select a Windows queue for a ZPL-compatible printer.";
                    return;
                }

                string title = Path.GetFileName(path) ?? "Thermal Canvas label";
                byte[] bytes = encoding.GetBytes(payload);
                Status.Text = $"Submitting ZPL to {queue}...";
                await Task.Run(() => Printer.SendToQueue(queue, title, bytes));
                Status.Text = $"Submitted RAW ZPL to {queue}.";
            }
        }
        catch (Exception error)
        {
            Status.Text = "Print failed. " + error.Message;
        }
        finally
        {
            PrintButton.IsEnabled = true;
        }
    }
}










