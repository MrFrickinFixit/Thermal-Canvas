using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ThermalCanvas;

public partial class MainWindow
{
    private void OpenLabelWizard(object sender, RoutedEventArgs e)
    {
        var wizard = new LabelWizard(CurrentDpi) { Owner = this };
        if (wizard.ShowDialog() != true || !ConfirmCloseDocument())
            return;

        string dpi = wizard.ResolutionDpi.ToString(CultureInfo.InvariantCulture);
        Dpi.SelectedItem = Dpi.Items.OfType<ComboBoxItem>().First(item => (string)item.Content == dpi);
        CanvasTool.SelectedIndex = 0;
        InspectorTabs.SelectedItem = ToolboxTab;
        LoadDocument(wizard.GeneratedZpl, null, Utf8);
        FitPreview(this, new RoutedEventArgs());
        savedSource = "";
        UpdateFileName();
        Status.Text = "Label created. Choose a canvas tool to add fields.";
    }

    private void ChangeCanvasTool(object sender, SelectionChangedEventArgs e)
    {
        if (Paper is null || CanvasTool is null)
            return;

        Paper.Cursor = CanvasTool.SelectedIndex > 0 ? Cursors.Cross : Cursors.Arrow;
        if (ready && CanvasTool.SelectedIndex > 0)
            Status.Text = $"Click the label to place {CanvasTool.SelectedItem}. Press Esc to return to Select / move.";
    }

    private void PlaceDesignField(Point point)
    {
        if (currentLabel is not { } label || CanvasTool.SelectedIndex <= 0)
        {
            Status.Text = "Create or open a complete label before placing a field.";
            return;
        }

        double x = point.X;
        double y = point.Y;
        if (SnapGrid.IsChecked == true && !Keyboard.Modifiers.HasFlag(ModifierKeys.Alt))
        {
            int step = GridSpacing;
            x = Math.Round(x / step, MidpointRounding.AwayFromZero) * step;
            y = Math.Round(y / step, MidpointRounding.AwayFromZero) * step;
        }

        var home = LabelPreview.Home(label.Commands);
        int sourceX = (int)Math.Clamp(Math.Round(x - home.X), 0, 32000);
        int sourceY = (int)Math.Clamp(Math.Round(y - home.Y), 0, 32000);
        bool isImage = CanvasTool.SelectedIndex > LabelDesign.Tools.Length;
        string snippet;
        if (isImage)
        {
            if (ChooseGraphic((int)Paper.Width - (int)x, (int)Paper.Height - (int)y) is not { } graphic)
                return;
            snippet = FormattableString.Invariant($"^FO{sourceX},{sourceY}{graphic.Command}^FS");
        }
        else
            snippet = LabelDesign.Field(CanvasTool.SelectedIndex - 1, sourceX, sourceY, CurrentDpi);
        InsertDesignField(label.End, snippet);
        CanvasTool.SelectedIndex = 0;
        Status.Text = "Field placed.";
    }

    private void InsertDesignField(int position, string snippet)
    {
        string newLine = Environment.NewLine;
        EditSource([new(position, 0, newLine + snippet + newLine)]);
        int index = fields.FindIndex(field => field.SourceStart >= position &&
            field.Drawable.Offset < position + newLine.Length + snippet.Length);
        if (index >= 0)
        {
            InspectorTabs.SelectedItem = FieldTab;
            SelectField(index);
            HighlightFieldSource(fields[index]);
            Paper.Focus();
        }
    }

    private bool IsStandalone(ZplField field) =>
        field.SourceEnd >= 3 && Editor.Text.AsSpan(field.SourceEnd - 3, 3).Equals("^FS", StringComparison.OrdinalIgnoreCase)
        && field.Commands.Where(command => command.Offset - 3 >= field.SourceStart).All(command =>
            command == field.Drawable || ZplProperties.IsFont(command.Code) ||
            command.Code is "^FO" or "^FT" or "^FB" or "^FH" or "^FR" or "^BY" or "^BC" or "^B3" or "^BQ");

    private void DuplicateField(object sender, RoutedEventArgs e)
    {
        EnsureCurrentPreview();
        if (SelectedField is not { } field || !IsStandalone(field))
            return;

        string copy = Editor.Text[field.SourceStart..field.SourceEnd];
        int x = Math.Clamp(field.X + 12, 0, 32000);
        int y = Math.Clamp(field.Y + 12, 0, 32000);
        if (field.Origin is { } origin && origin.Offset - 3 >= field.SourceStart)
        {
            int offset = origin.Offset - field.SourceStart;
            string args = ZplProperties.MergeArguments(origin, origin.Code,
                [x.ToString(CultureInfo.InvariantCulture), y.ToString(CultureInfo.InvariantCulture)]);
            copy = copy.Remove(offset, origin.Length).Insert(offset, args);
        }
        else
            copy = FormattableString.Invariant($"^FO{x},{y}") + copy;

        InsertDesignField(field.SourceEnd, copy);
        Status.Text = "Field duplicated.";
    }

    private void DeleteField(object sender, RoutedEventArgs e)
    {
        EnsureCurrentPreview();
        if (SelectedField is not { } field || !IsStandalone(field))
            return;

        // ^BY establishes defaults for later barcodes as well as for the selected field.
        string defaults = string.Concat(field.Commands.Where(command => command.Code == "^BY" &&
            command.Offset - 3 >= field.SourceStart).Select(command => "^BY" + command.Arguments));
        SelectField(-1);
        EditSource([new(field.SourceStart, field.SourceEnd - field.SourceStart, defaults)]);
        Status.Text = "Field deleted.";
    }

    private void AlignField(object sender, RoutedEventArgs e)
    {
        EnsureCurrentPreview();
        if (SelectedField is not { } field || SelectedVisual() is not { } visual)
            return;

        Rect bounds = FieldBounds(visual);
        if (additionalFields.Count > 0)
        {
            ApplyGroupMoves(GroupBounds().Where(item => item.Field != field).Select(item =>
            {
                Rect other = item.Bounds;
                return AlignmentChoice.SelectedIndex switch
                {
                    0 => (item.Field, bounds.Left - other.Left, 0d),
                    1 => (item.Field, bounds.Right - other.Right, 0d),
                    2 => (item.Field, 0d, bounds.Top - other.Top),
                    3 => (item.Field, 0d, bounds.Bottom - other.Bottom),
                    _ => (item.Field, bounds.Left - other.Left + (bounds.Width - other.Width) / 2,
                        bounds.Top - other.Top + (bounds.Height - other.Height) / 2)
                };
            }).ToArray());
            return;
        }
        (double x, double y) = AlignmentChoice.SelectedIndex switch
        {
            0 => (-bounds.Left, 0),
            1 => (Paper.Width - bounds.Right, 0),
            2 => (0, -bounds.Top),
            3 => (0, Paper.Height - bounds.Bottom),
            _ => ((Paper.Width - bounds.Width) / 2 - bounds.Left, (Paper.Height - bounds.Height) / 2 - bounds.Top)
        };
        MoveField(field, field.X + x, field.Y + y);
    }

    private bool HandleDesignKey(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && CanvasTool.SelectedIndex > 0)
            CanvasTool.SelectedIndex = 0;
        else if (e.Key == Key.Delete && Keyboard.Modifiers == ModifierKeys.None && DeleteFieldButton.IsEnabled)
            DeleteField(this, e);
        else if (e.Key == Key.D && Keyboard.Modifiers == ModifierKeys.Control && DuplicateButton.IsEnabled)
            DuplicateField(this, e);
        else if (e.Key == Key.Z && Keyboard.Modifiers == ModifierKeys.Control)
            Editor.Undo();
        else if (e.Key == Key.Y && Keyboard.Modifiers == ModifierKeys.Control)
            Editor.Redo();
        else
            return false;

        e.Handled = true;
        return true;
    }
}
