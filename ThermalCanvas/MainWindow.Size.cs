using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ThermalCanvas;

public partial class MainWindow
{
    private ComboBox sizeUnit = null!;
    private NumericStepper stockWidth = null!;
    private NumericStepper stockHeight = null!;
    private (int Page, int Dpi, double Width, double Height)? displayedSize;
    private int previousSizeUnit;

    private void InitializeSizeEditor()
    {
        sizeUnit = new ComboBox { ItemsSource = new[] { "Dots", "Inches", "Millimeters" }, SelectedIndex = 0 };
        SizeProperties.Children.Add(new Label { Content = "Size units", Target = sizeUnit });
        SizeProperties.Children.Add(sizeUnit);
        SizeProperties.Children.Add(new Label { Content = "Width" });
        SizeProperties.Children.Add(new Grid());
        SizeProperties.Children.Add(new Label { Content = "Height" });
        SizeProperties.Children.Add(new Grid());
        var apply = new Button { Content = "Apply size", Margin = new Thickness(0, 7, 0, 8) };
        apply.Click += ApplyStockDimensions;
        SizeProperties.Children.Add(apply);
        sizeUnit.SelectionChanged += ChangeSizeUnit;
        InstallSizeSteppers(0);
    }

    private void InstallSizeSteppers(int unit)
    {
        decimal increment = unit switch { 1 => 0.01m, 2 => 0.1m, _ => 1m };
        decimal largest = 30000m / DotsPerUnit(unit);
        stockWidth = new NumericStepper(1m / DotsPerUnit(unit), largest, increment, "Label width");
        stockHeight = new NumericStepper(1m / DotsPerUnit(unit), largest, increment, "Label height");
        ReplaceSizeStepper(2, 3, stockWidth);
        ReplaceSizeStepper(4, 5, stockHeight);
    }

    private void ReplaceSizeStepper(int labelIndex, int inputIndex, NumericStepper control)
    {
        SizeProperties.Children.RemoveAt(inputIndex);
        SizeProperties.Children.Insert(inputIndex, control);
        ((Label)SizeProperties.Children[labelIndex]).Target = control.Input;
    }

    private decimal DotsPerUnit(int unit) => unit switch { 1 => CurrentDpi, 2 => CurrentDpi / 25.4m, _ => 1 };

    private void ChangeSizeUnit(object sender, SelectionChangedEventArgs e)
    {
        int unit = sizeUnit.SelectedIndex;
        bool hasWidth = ReadSize(stockWidth.Text, previousSizeUnit, out int width);
        bool hasHeight = ReadSize(stockHeight.Text, previousSizeUnit, out int height);
        previousSizeUnit = unit;
        InstallSizeSteppers(unit);
        stockWidth.Text = DisplaySize(hasWidth ? width : (int)Paper.Width, unit);
        stockHeight.Text = DisplaySize(hasHeight ? height : (int)Paper.Height, unit);
    }

    private string DisplaySize(int dots, int unit) =>
        (dots / DotsPerUnit(unit)).ToString("0.####", CultureInfo.InvariantCulture);

    private void UpdateSizeEditor()
    {
        var actual = (Page: page, Dpi: CurrentDpi, Width: Paper.Width, Height: Paper.Height);
        EffectiveSize.Text = currentLabel is null ? "" : $"{actual.Width:0} × {actual.Height:0} dots";
        if (displayedSize == actual)
            return;

        if (displayedSize?.Dpi != actual.Dpi)
            InstallSizeSteppers(sizeUnit.SelectedIndex);

        displayedSize = actual;
        stockWidth.Text = DisplaySize((int)actual.Width, sizeUnit.SelectedIndex);
        stockHeight.Text = DisplaySize((int)actual.Height, sizeUnit.SelectedIndex);
    }

    private bool ReadSize(string input, int unit, out int dots)
    {
        dots = 0;
        if (!decimal.TryParse(input.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal measure) ||
            measure <= 0 || measure > 30001)
            return false;
        decimal rounded = Math.Round(measure * DotsPerUnit(unit), MidpointRounding.AwayFromZero);
        if (rounded is < 1 or > 30000)
            return false;

        dots = (int)rounded;
        return true;
    }

    private void UseStockSize(object sender, RoutedEventArgs e)
    {
        if (StockSize.SelectedItem is not ComboBoxItem { Tag: string size })
            return;

        string[] inches = size.Split(',');
        int unit = sizeUnit.SelectedIndex;
        stockWidth.Text = DisplaySize(int.Parse(inches[0], CultureInfo.InvariantCulture) * CurrentDpi, unit);
        stockHeight.Text = DisplaySize(int.Parse(inches[1], CultureInfo.InvariantCulture) * CurrentDpi, unit);
        ApplyStockDimensions(sender, e);
    }

    private void ApplyStockDimensions(object sender, RoutedEventArgs e)
    {
        int unit = sizeUnit.SelectedIndex;
        var dimensions = new[] { stockWidth.Text, stockHeight.Text };
        EnsureCurrentPreview();
        if (currentLabel is not { } label)
            return;

        if (!ReadSize(dimensions[0], unit, out int width) || !ReadSize(dimensions[1], unit, out int height))
        {
            Status.Text = "Enter a width and height between 1 and 30,000 printer dots in the selected units.";
            return;
        }

        var edits = new List<ZplEdit>();
        var missing = new List<string>();
        foreach ((string code, int dots) in new[] { ("^PW", width), ("^LL", height) })
        {
            string value = dots.ToString(CultureInfo.InvariantCulture);
            if (label.Commands.LastOrDefault(command => command.Code == code) is { } command)
            {
                string arguments = ZplProperties.MergeArguments(command, code, [value]);
                if (arguments != command.Arguments)
                    edits.Add(new(command.Offset, command.Length, arguments));
            }
            else
                missing.Add(code + value);
        }
        if (missing.Count > 0)
            edits.Add(new(label.Start, 0, Environment.NewLine + string.Join(Environment.NewLine, missing) + Environment.NewLine));

        if (edits.Count > 0)
            EditSource(edits);
        Status.Text = $"Label size set to {width} × {height} dots at {CurrentDpi} DPI.";
    }
}

