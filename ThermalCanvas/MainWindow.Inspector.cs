using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ThermalCanvas;

public partial class MainWindow
{
    private sealed record PropertyGroup(string Code, ZplCommand? Command, ZplParameter[] Parameters,
        PropertyInput[] Inputs, string[] Initial);

    private sealed record PropertyInput(Control Control, Func<string> Read);

    private readonly List<PropertyGroup> fieldGroups = [];
    private readonly List<PropertyGroup> labelGroups = [];
    private List<ZplField> fields = [];
    private ZplLabel? currentLabel;
    private string renderedSource = "";
    private int renderedPage = -1;
    private int selectedField = -1;
    private bool populatingInspector;
    private Rectangle? selectionOutline;
    private SourceHighlight? sourceHighlight;

    private ZplField? SelectedField => selectedField >= 0 && selectedField < fields.Count ? fields[selectedField] : null;

    private void RefreshInspector(ZplLabel? label)
    {
        if (renderedSource == Editor.Text && renderedPage == page)
            return;

        if (renderedPage != page)
        {
            selectedField = -1;
            additionalFields.Clear();
            sourceHighlight?.SetRange(0, 0);
        }

        renderedSource = Editor.Text;
        renderedPage = page;
        currentLabel = label;
        fields = Zpl.ReadFields(label);
        if (selectedField >= fields.Count)
            selectedField = -1;
        additionalFields.RemoveWhere(index => index >= fields.Count);
        RefreshGroupControls();

        populatingInspector = true;
        FieldList.ItemsSource = fields;
        FieldList.SelectedIndex = selectedField;
        populatingInspector = false;

        RefreshVariableTargets();
        BuildFieldProperties();
        LabelProperties.Children.Clear();
        labelGroups.Clear();
        ApplyLabelButton.IsEnabled = StockButton.IsEnabled = SizeProperties.IsEnabled = label is not null;
        if (label is null)
        {
            AddHint(LabelProperties, "Open or insert a complete label to edit its settings.");
            return;
        }

        AddHint(LabelProperties, "Settings apply to the current label and are saved in its ZPL. Blank values use printer defaults.");
        foreach ((string code, string title) in new[]
        {
            ("^LH", "Label home"), ("^PQ", "Copies")
        })
        {
            AddGroup(LabelProperties, labelGroups, title, code, label.Commands.LastOrDefault(c => c.Code == code),
                ZplProperties.ForCommand(code));
        }
    }

    private void BuildFieldProperties()
    {
        FieldProperties.Children.Clear();
        fieldGroups.Clear();
        bool enabled = SelectedField is not null;
        ApplyFieldButton.IsEnabled = SourceButton.IsEnabled = CenterXButton.IsEnabled = CenterYButton.IsEnabled = enabled;
        AlignButton.IsEnabled = enabled;
        DuplicateButton.IsEnabled = DeleteFieldButton.IsEnabled =
            additionalFields.Count == 0 && SelectedField is { } candidate && IsStandalone(candidate);
        if (SelectedField is not { } field)
        {
            AddHint(FieldProperties, "Select a field on the label or from the list.");
            return;
        }

        AddGroup(FieldProperties, fieldGroups, "Position", field.Origin?.Code ?? "^FO", field.Origin,
            [ZplProperties.X, ZplProperties.Y], initial: field.Origin is null ? ["0", "0"] : null);

        foreach (ZplCommand command in field.Commands.Where(c => c == field.Drawable || ZplProperties.IsFont(c.Code)
                     || c.Code is "^BC" or "^B3" or "^BQ" or "^BY" or "^FB"))
        {
            AddGroup(FieldProperties, fieldGroups, CommandTitle(command.Code), command.Code, command,
                ZplProperties.ForCommand(command.Code));
        }

        if (field.Name == "Text" && !field.Commands.Any(c => ZplProperties.IsFont(c.Code)))
            AddGroup(FieldProperties, fieldGroups, "Font", "^A0", null, ZplProperties.ForCommand("^A0"));
    }

    private static string CommandTitle(string code) => code switch
    {
        "^FD" => "Content",
        "^FB" => "Text block",
        "^BY" => "Barcode defaults",
        "^BC" => "Code 128",
        "^B3" => "Code 39",
        "^BQ" => "QR code",
        "^GB" => "Box",
        "^GC" => "Circle",
        "^GE" => "Ellipse",
        "^GF" => "Image",
        _ => "Font"
    };

    private static void AddHint(Panel panel, string text) =>
        panel.Children.Add(new TextBlock
        {
            Text = text, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 2, 0, 8)
        });

    private static void AddGroup(Panel panel, List<PropertyGroup> groups, string title, string code,
        ZplCommand? command, ZplParameter[] parameters, string[]? initial = null)
    {
        panel.Children.Add(new TextBlock
        {
            Text = $"{title}  {code}", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 3)
        });

        initial ??= parameters.Select((_, index) => code == "^FD"
            ? command?.Arguments ?? "" : command?.Part(index) ?? "").ToArray();
        var inputs = new PropertyInput[parameters.Length];
        for (int index = 0; index < parameters.Length; index++)
        {
            ZplParameter parameter = parameters[index];
            var (element, input) = MakePropertyInput(parameter, initial[index]);
            element.Margin = new Thickness(0, 0, 0, 4);
            panel.Children.Add(new Label
            {
                Content = parameters[index].Name, Target = input.Control, Padding = new Thickness(0, 2, 0, 2)
            });
            panel.Children.Add(element);
            inputs[index] = input;
        }

        groups.Add(new(code, command, parameters, inputs, initial));
    }

    private static (FrameworkElement Element, PropertyInput Input) MakePropertyInput(ZplParameter parameter, string value)
    {
        if (parameter.Choices is { } choices)
        {
            var options = new List<ZplChoice> { new("", "Printer default") };
            options.AddRange(choices);
            ZplChoice? selected = options.FirstOrDefault(option => option.Value.Equals(value, StringComparison.OrdinalIgnoreCase));
            if (selected is null)
            {
                selected = new(value, $"Current value ({value})");
                options.Add(selected);
            }

            var box = new ComboBox { ItemsSource = options, DisplayMemberPath = nameof(ZplChoice.Label), SelectedItem = selected };
            return (box, new(box, () =>
            {
                string chosen = (box.SelectedItem as ZplChoice)?.Value ?? "";
                return chosen.Equals(value, StringComparison.OrdinalIgnoreCase) ? value : chosen;
            }));
        }

        if (parameter.Increment > 0)
        {
            var stepper = new NumericStepper(parameter.Minimum, parameter.Maximum, parameter.Increment, parameter.Name) { Text = value };
            return (stepper, new(stepper.Input, () => stepper.Text));
        }

        var text = new TextBox { Text = value };
        return (text, new(text, () => text.Text));
    }

    private void FieldPicked(object sender, SelectionChangedEventArgs e)
    {
        if (!ready || populatingInspector)
            return;

        int index = FieldList.SelectedIndex;
        EnsureCurrentPreview();
        SelectField(index < fields.Count ? index : -1);
    }

    private void SelectField(int index)
    {
        additionalFields.Clear();
        if (selectedField != index)
        {
            selectedField = index;
            populatingInspector = true;
            FieldList.SelectedIndex = index;
            populatingInspector = false;
            BuildFieldProperties();
            SyncVariableTarget();
        }

        RefreshGroupControls();
        UpdateSelectionOutline();
    }

    private FrameworkElement? SelectedVisual() =>
        Paper.Children.OfType<FrameworkElement>().FirstOrDefault(element => element.Tag is ZplCommand drawable
            && drawable == SelectedField?.Drawable);

    private Rect FieldBounds(FrameworkElement element)
    {
        Paper.UpdateLayout();
        return element.TransformToAncestor(Paper).TransformBounds(new Rect(element.RenderSize));
    }

    private void UpdateSelectionOutline()
    {
        if (selectionOutline is not null)
            Paper.Children.Remove(selectionOutline);

        selectionOutline = null;
        if (SelectedVisual() is not { } visual)
        {
            DrawDesignOverlays();
            return;
        }

        Rect bounds = FieldBounds(visual);
        selectionOutline = new Rectangle
        {
            Width = bounds.Width + 4, Height = bounds.Height + 4, Stroke = Brushes.Teal,
            StrokeThickness = 2, StrokeDashArray = new DoubleCollection([3, 2]), IsHitTestVisible = false
        };
        Canvas.SetLeft(selectionOutline, bounds.Left - 2);
        Canvas.SetTop(selectionOutline, bounds.Top - 2);
        Paper.Children.Add(selectionOutline);
        DrawDesignOverlays();
    }

    private void GoToFieldSource(object sender, RoutedEventArgs e)
    {
        EnsureCurrentPreview();
        if (SelectedField is not { } field)
            return;

        Editor.Focus();
        HighlightFieldSource(field);
    }

    private void HighlightFieldSource(ZplField field)
    {
        int length = field.SourceEnd - field.SourceStart;
        Editor.Select(field.SourceStart, length);
        int firstLine = Editor.GetLineIndexFromCharacterIndex(field.SourceStart);
        int lastLine = Editor.GetLineIndexFromCharacterIndex(field.SourceEnd - 1);
        if (firstLine >= 0 && (firstLine < Editor.GetFirstVisibleLineIndex() || lastLine > Editor.GetLastVisibleLineIndex()))
            Editor.ScrollToLine(firstLine);

        if (sourceHighlight is null && AdornerLayer.GetAdornerLayer(Editor) is { } layer)
        {
            sourceHighlight = new SourceHighlight(Editor);
            layer.Add(sourceHighlight);
        }

        sourceHighlight?.SetRange(field.SourceStart, length);
    }

    private void ApplyField(object sender, RoutedEventArgs e)
    {
        if (SelectedField is not { } field || renderedSource != Editor.Text)
            return;

        ApplyGroups(fieldGroups, field.Drawable.Offset - 3, false);
    }

    private void ApplyLabel(object sender, RoutedEventArgs e)
    {
        EnsureCurrentPreview();
        if (currentLabel is { } label)
            ApplyGroups(labelGroups, label.Start, true);
    }

    private void ApplyGroups(List<PropertyGroup> groups, int insertion, bool labelLevel)
    {
        var edits = new List<ZplEdit>();
        var added = new List<string>();
        foreach (PropertyGroup group in groups)
        {
            var changes = new string?[group.Inputs.Length];
            for (int i = 0; i < group.Inputs.Length; i++)
            {
                var parameter = group.Parameters[i];
                string value = group.Code == "^FD" ? group.Inputs[i].Read() : group.Inputs[i].Read().Trim();
                if (value == group.Initial[i])
                    continue;

                if (value.Length > 0 && !parameter.IsValid(value))
                {
                    Status.Text = $"Invalid value for {parameter.Name}.";
                    group.Inputs[i].Control.Focus();
                    if (group.Inputs[i].Control is TextBox text)
                        text.SelectAll();
                    return;
                }

                changes[i] = value;
            }

            if (changes.All(value => value is null))
                continue;

            string arguments = ZplProperties.MergeArguments(group.Command, group.Code, changes);
            if (group.Command is { } command)
                edits.Add(new(command.Offset, command.Length, arguments));
            else if (arguments.Trim(',').Length > 0)
                added.Add(group.Code + arguments);
        }

        if (added.Count > 0)
            edits.Add(new(insertion, 0, labelLevel ? Environment.NewLine + string.Join(Environment.NewLine, added)
                + Environment.NewLine : string.Concat(added)));

        if (edits.Count > 0)
        {
            EditSource(edits);
            Status.Text = labelLevel ? "Updated label settings in ZPL." : "Updated field properties in ZPL.";
        }
    }

    private void EditSource(IReadOnlyList<ZplEdit> edits)
    {
        string source = Editor.Text;
        int start = edits.Min(edit => edit.Offset);
        int end = edits.Max(edit => edit.Offset + edit.Length);
        string replacement = source[start..end];
        foreach (ZplEdit edit in edits.OrderByDescending(edit => edit.Offset))
        {
            int offset = edit.Offset - start;
            replacement = replacement.Remove(offset, edit.Length).Insert(offset, edit.Text);
        }

        Editor.LockCurrentUndoUnit();
        Editor.BeginChange();
        try
        {
            Editor.Select(start, end - start);
            Editor.SelectedText = replacement;
        }
        finally
        {
            Editor.EndChange();
            Editor.LockCurrentUndoUnit();
        }

        previewTimer.Stop();
        RenderPreview();
    }

    private void MoveField(ZplField field, double targetX, double targetY)
    {
        if (PositionEdit(field, targetX, targetY) is not { } edit)
            return;

        EditSource([edit]);
        if (SelectedField is { } updated)
            HighlightFieldSource(updated);
    }

    private static ZplEdit? PositionEdit(ZplField field, double targetX, double targetY)
    {
        int x = (int)Math.Clamp(Math.Round(targetX), 0, 32000);
        int y = (int)Math.Clamp(Math.Round(targetY), 0, 32000);
        if (x == field.X && y == field.Y)
            return null;

        string args = ZplProperties.MergeArguments(field.Origin, field.Origin?.Code ?? "^FO",
            [x.ToString(CultureInfo.InvariantCulture), y.ToString(CultureInfo.InvariantCulture)]);
        return field.Origin is { } origin ? new(origin.Offset, origin.Length, args)
            : new(field.Drawable.Offset - 3, 0, "^FO" + args);
    }

    private void CenterField(object sender, RoutedEventArgs e)
    {
        EnsureCurrentPreview();
        if (SelectedField is not { } field || SelectedVisual() is not { } visual)
            return;

        Rect bounds = FieldBounds(visual);
        double dx = sender == CenterXButton ? (Paper.Width - bounds.Width) / 2 - bounds.Left : 0;
        double dy = sender == CenterYButton ? (Paper.Height - bounds.Height) / 2 - bounds.Top : 0;
        MoveField(field, field.X + dx, field.Y + dy);
    }

    private void NudgeField(object sender, KeyEventArgs e)
    {
        if (HandleDesignKey(e))
            return;

        EnsureCurrentPreview();
        if (SelectedField is not { } field ||
            (Keyboard.Modifiers & ~ModifierKeys.Shift) != ModifierKeys.None)
            return;

        int step = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? 10 : 1;
        (int dx, int dy) = e.Key switch
        {
            Key.Left => (-step, 0), Key.Right => (step, 0),
            Key.Up => (0, -step), Key.Down => (0, step), _ => (0, 0)
        };
        if (dx == 0 && dy == 0)
            return;

        e.Handled = true;
        MoveField(field, field.X + dx, field.Y + dy);
    }

    private int GridSpacing => int.TryParse(GridStep.Text, out int step) && step is >= 2 and <= 999 ? step : 20;

    private void GridChanged(object sender, RoutedEventArgs e)
    {
        if (!ready)
            return;

        if (ShowGrid.IsChecked != true)
        {
            Paper.Background = Brushes.White;
            return;
        }

        int step = GridSpacing;
        var drawing = new DrawingGroup();
        using (DrawingContext context = drawing.Open())
        {
            context.DrawRectangle(Brushes.White, null, new Rect(0, 0, step, step));
            var pen = new Pen(new SolidColorBrush(Color.FromRgb(212, 222, 231)), 1);
            context.DrawLine(pen, new Point(0.5, 0), new Point(0.5, step));
            context.DrawLine(pen, new Point(0, 0.5), new Point(step, 0.5));
        }

        Paper.Background = new DrawingBrush(drawing)
        {
            TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, step, step)
        };
    }

    private void ClearPointer(object sender, MouseEventArgs e) => PointerPosition.Text = "";

    private Point DragPosition(ZplField field, Point pointer)
    {
        Vector delta = pointer - dragStart;
        double x = field.X + delta.X;
        double y = field.Y + delta.Y;
        if (SnapGrid.IsChecked == true && !Keyboard.Modifiers.HasFlag(ModifierKeys.Alt))
        {
            int step = GridSpacing;
            x = Math.Abs(delta.X) < 0.5 ? field.X : Math.Round(x / step, MidpointRounding.AwayFromZero) * step;
            y = Math.Abs(delta.Y) < 0.5 ? field.Y : Math.Round(y / step, MidpointRounding.AwayFromZero) * step;
        }

        return new Point(Math.Clamp(Math.Round(x), 0, 32000), Math.Clamp(Math.Round(y), 0, 32000));
    }
}





