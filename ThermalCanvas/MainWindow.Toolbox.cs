using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ThermalCanvas;

public partial class MainWindow
{
    private readonly HashSet<int> additionalFields = [];
    private readonly List<FrameworkElement> designOverlays = [];
    private bool resizing;

    private void InitializeToolbox()
    {
        AddToolGroup("Selection", [0]);
        AddToolGroup("Text", [1, 10]);
        AddToolGroup("Shapes and rules", [2, 5, 6, 8, 9]);
        AddToolGroup("Barcodes", [3, 4, 7]);
        AddToolGroup("Graphics", [11]);
        AddHint(ToolboxPanel, "Choose a tool and click the label to place it. Shift-click fields to select several for alignment.");

        void AddToolGroup(string heading, int[] indices)
        {
            ToolboxPanel.Children.Add(new TextBlock
            {
                Text = heading, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 4)
            });
            var buttons = new WrapPanel();
            foreach (int index in indices)
            {
                int tool = index;
                var button = new Button { Content = CanvasTool.Items[tool], Margin = new Thickness(0, 0, 5, 5) };
                button.Click += (_, _) => CanvasTool.SelectedIndex = tool;
                buttons.Children.Add(button);
            }
            ToolboxPanel.Children.Add(buttons);
        }
    }

    private void OpenToolbox(object sender, RoutedEventArgs e) => InspectorTabs.SelectedItem = ToolboxTab;

    private RasterGraphic? ChooseGraphic(int width, int height)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose a logo or image",
            Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff)|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff"
        };
        if (dialog.ShowDialog(this) != true)
            return null;

        try
        {
            return RasterGraphic.Import(dialog.FileName, Math.Clamp(width, 8, 880), Math.Clamp(height, 1, 880));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or FileFormatException or NotSupportedException or ArgumentException)
        {
            Status.Text = "Could not import the image. " + error.Message;
            return null;
        }
    }

    private void SelectCanvasField(int index, bool extend)
    {
        if (extend && index >= 0 && selectedField >= 0 && index != selectedField)
        {
            if (!additionalFields.Remove(index))
                additionalFields.Add(index);
            RefreshGroupControls();
            UpdateSelectionOutline();
        }
        else
            SelectField(index);
    }

    private void RefreshGroupControls()
    {
        int count = SelectedField is null ? 0 : 1 + additionalFields.Count;
        GroupSelection.Text = count > 1 ? $"{count} fields selected" : "";
        DistributeX.IsEnabled = DistributeY.IsEnabled = count >= 3;
        DuplicateButton.IsEnabled = DeleteFieldButton.IsEnabled =
            count == 1 && SelectedField is { } field && IsStandalone(field);
    }

    private void DrawDesignOverlays()
    {
        foreach (FrameworkElement element in designOverlays)
            Paper.Children.Remove(element);
        designOverlays.Clear();

        foreach (var visual in Paper.Children.OfType<FrameworkElement>()
                     .Where(element => element.Tag is ZplCommand drawable &&
                         additionalFields.Any(index => index < fields.Count && fields[index].Drawable == drawable)).ToArray())
        {
            Rect bounds = FieldBounds(visual);
            AddOverlay(new Rectangle
            {
                Width = bounds.Width, Height = bounds.Height, Stroke = Brushes.Teal,
                StrokeThickness = 2, StrokeDashArray = [2, 2], IsHitTestVisible = false
            }, bounds.Right - bounds.Width, bounds.Bottom - bounds.Height);
        }

        if (additionalFields.Count != 0 || SelectedField is not { } field || SelectedVisual() is not { } selected ||
            field.Drawable.Code is not ("^GB" or "^GE" or "^GC" or "^GF") ||
            (field.Drawable.Code == "^GF" && RasterGraphic.Read(field.Drawable) is null))
            return;

        Rect start = FieldBounds(selected);
        double gripSize = 10 / (Zoom.Value / 100);
        var handle = new Thumb
        {
            Width = gripSize, Height = gripSize, Background = Brushes.Teal, Cursor = Cursors.SizeNWSE,
            ToolTip = "Drag to resize", Focusable = false
        };
        System.Windows.Automation.AutomationProperties.SetName(handle, "Resize selected field");
        AddOverlay(handle, start.Right - gripSize / 2, start.Bottom - gripSize / 2);
        handle.DragStarted += (_, _) => resizing = true;
        handle.DragDelta += (_, _) =>
        {
            Point cursor = Mouse.GetPosition(Paper);
            Canvas.SetLeft(handle, cursor.X - gripSize / 2);
            Canvas.SetTop(handle, cursor.Y - gripSize / 2);
            if (selectionOutline is { } outline)
            {
                outline.Width = Math.Max(4, cursor.X - start.Left + 4);
                outline.Height = Math.Max(4, cursor.Y - start.Top + 4);
            }
        };
        handle.DragCompleted += (_, args) =>
        {
            resizing = false;
            if (!args.Canceled && renderedSource == Editor.Text)
            {
                Point cursor = Mouse.GetPosition(Paper);
                ResizeDesignField(field, cursor.X - start.Left, cursor.Y - start.Top);
            }
            RenderPreview();
        };
    }

    private void AddOverlay(FrameworkElement element, double x, double y)
    {
        Canvas.SetLeft(element, x);
        Canvas.SetTop(element, y);
        Paper.Children.Add(element);
        designOverlays.Add(element);
    }

    private void ResizeDesignField(ZplField field, double targetWidth, double targetHeight)
    {
        int step = SnapGrid.IsChecked == true && !Keyboard.Modifiers.HasFlag(ModifierKeys.Alt) ? GridSpacing : 1;
        int Size(double value, int min, int max) =>
            (int)Math.Clamp(Math.Round(value / step, MidpointRounding.AwayFromZero) * step, min, max);
        string Dots(int value) => value.ToString(CultureInfo.InvariantCulture);
        ZplCommand command = field.Drawable;
        string arguments;
        if (command.Code == "^GF" && RasterGraphic.Read(command) is { } raster)
        {
            int width = Size(targetWidth, 8, 1600);
            int height = Size(targetHeight, 1, Math.Min(1600, 99999 / ((width + 7) / 8)));
            arguments = raster.Resize(width, height).Command[3..];
        }
        else if (command.Code == "^GC")
            arguments = ZplProperties.MergeArguments(command, command.Code,
                [Dots(Size(Math.Max(targetWidth, targetHeight), Math.Clamp(command.Number(1, 1), 1, 32000), 32000))]);
        else
        {
            int stroke = Math.Clamp(command.Number(2, 1), 1, 32000);
            bool horizontal = command.Code == "^GB" && command.Number(1, stroke) == 0;
            bool vertical = command.Code == "^GB" && command.Number(0, stroke) == 0;
            arguments = ZplProperties.MergeArguments(command, command.Code,
                [vertical ? "0" : Dots(Size(targetWidth, stroke, 32000)),
                    horizontal ? "0" : Dots(Size(targetHeight, stroke, 32000))]);
        }

        if (arguments != command.Arguments)
            EditSource([new(command.Offset, command.Length, arguments)]);
    }

    private List<(ZplField Field, Rect Bounds)> GroupBounds()
    {
        var group = new List<(ZplField, Rect)>();
        var indices = new HashSet<int>(additionalFields) { selectedField };
        foreach (var visual in Paper.Children.OfType<FrameworkElement>())
        {
            if (visual.Tag is not ZplCommand drawable)
                continue;
            int index = fields.FindIndex(field => field.Drawable == drawable);
            if (indices.Contains(index) && index >= 0)
                group.Add((fields[index], FieldBounds(visual)));
        }
        return group;
    }

    private void DistributeFields(object sender, RoutedEventArgs e)
    {
        EnsureCurrentPreview();
        var group = GroupBounds();
        if (group.Count < 3)
            return;

        bool horizontal = sender == DistributeX;
        double Start(Rect bounds) => horizontal ? bounds.Left : bounds.Top;
        double Extent(Rect bounds) => horizontal ? bounds.Width : bounds.Height;
        var ordered = group.OrderBy(item => Start(item.Bounds)).ToArray();
        double space = (Start(ordered[^1].Bounds) + Extent(ordered[^1].Bounds) -
            Start(ordered[0].Bounds) - ordered.Sum(item => Extent(item.Bounds))) / (ordered.Length - 1);
        double cursor = Start(ordered[0].Bounds);
        ApplyGroupMoves(ordered.Select(item =>
        {
            double delta = cursor - Start(item.Bounds);
            cursor += Extent(item.Bounds) + space;
            return (item.Field, horizontal ? delta : 0, horizontal ? 0 : delta);
        }).ToArray());
    }

    private void ApplyGroupMoves(IEnumerable<(ZplField Field, double Dx, double Dy)> moves)
    {
        var edits = moves.Select(item => PositionEdit(item.Field, item.Field.X + item.Dx, item.Field.Y + item.Dy))
            .OfType<ZplEdit>().ToArray();
        var sharedOrigins = fields.Where(field => field.Origin is not null).GroupBy(field => field.Origin!.Offset)
            .Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet();
        if (edits.Any(edit => sharedOrigins.Contains(edit.Offset)))
        {
            Status.Text = "These fields share one ZPL origin. Give each field its own origin before arranging them.";
            return;
        }

        if (edits.Length > 0)
            EditSource(edits);
    }
}
