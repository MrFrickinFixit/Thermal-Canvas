using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace ThermalCanvas;

public partial class LabelWizard : Window
{
    private static readonly Dictionary<string, string> PreviewValues = new(StringComparer.Ordinal)
    {
        ["PRODUCT"] = "Product name", ["SKU"] = "SKU-1042", ["ASSET_ID"] = "ASSET-1042",
        ["RECIPIENT"] = "Recipient name", ["ADDRESS"] = "100 Example Street", ["REFERENCE"] = "REF-1042"
    };

    private NumericStepper widthEntry = null!;
    private NumericStepper heightEntry = null!;
    private bool ready;
    private bool layoutStep;
    private int previousUnits;

    public LabelWizard(int dpi)
    {
        InitializeComponent();
        foreach (ComboBoxItem item in Resolution.Items)
        {
            if ((string)item.Content == dpi.ToString(CultureInfo.InvariantCulture))
                Resolution.SelectedItem = item;
        }

        ReplaceDimensionInputs("4", "2");
        ready = true;
        ShowStep(false);
    }

    internal int ResolutionDpi => int.Parse((string)((ComboBoxItem)Resolution.SelectedItem).Content, CultureInfo.InvariantCulture);
    internal string GeneratedZpl { get; private set; } = "";

    private void ShowStep(bool showLayout)
    {
        layoutStep = showLayout;
        StockStep.Visibility = showLayout ? Visibility.Collapsed : Visibility.Visible;
        LayoutStep.Visibility = showLayout ? Visibility.Visible : Visibility.Collapsed;
        BackButton.IsEnabled = showLayout;
        NextButton.Content = showLayout ? "Create label" : "Next";
        StepTitle.Text = showLayout ? "2. Starter layout" : "1. Label stock";
        UpdatePreview();
    }

    private void Back(object sender, RoutedEventArgs e) => ShowStep(false);

    private void Advance(object sender, RoutedEventArgs e)
    {
        if (!TryBuild(out string zpl, out _, out _))
        {
            UpdatePreview();
            return;
        }

        if (!layoutStep)
        {
            ShowStep(true);
            return;
        }

        GeneratedZpl = zpl;
        DialogResult = true;
    }

    private void StockChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ready)
            return;

        CustomDimensions.Visibility = Stock.SelectedIndex == Stock.Items.Count - 1 ? Visibility.Visible : Visibility.Collapsed;
        UpdatePreview();
    }

    private void ConfigurationChanged(object sender, RoutedEventArgs e)
    {
        if (ready)
            UpdatePreview();
    }

    private void UnitChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ready)
            return;

        decimal from = DotsPerUnit(previousUnits);
        decimal to = DotsPerUnit(Units.SelectedIndex);
        string width = ConvertSize(widthEntry.Text, from, to);
        string height = ConvertSize(heightEntry.Text, from, to);
        previousUnits = Units.SelectedIndex;
        ReplaceDimensionInputs(width, height);
        UpdatePreview();
    }

    private static string ConvertSize(string value, decimal from, decimal to) =>
        decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal number) &&
        number > 0 && number <= 30000
            ? (number * from / to).ToString(to == 1 ? "0" : "0.####", CultureInfo.InvariantCulture)
            : value;

    private void ReplaceDimensionInputs(string width, string height)
    {
        DimensionInputs.Children.Clear();
        decimal step = Units.SelectedIndex switch { 1 => 0.1m, 2 => 1m, _ => 0.01m };
        decimal unit = DotsPerUnit(Units.SelectedIndex);

        NumericStepper AddDimension(string name, string text)
        {
            var input = new NumericStepper(1 / unit, 30000 / unit, step, name) { Text = text };
            DimensionInputs.Children.Add(new Label { Content = name, Target = input.Input });
            DimensionInputs.Children.Add(input);
            input.Input.TextChanged += ConfigurationChanged;
            return input;
        }

        widthEntry = AddDimension("Width", width);
        heightEntry = AddDimension("Height", height);
    }

    private decimal DotsPerUnit(int unit) => unit switch { 1 => ResolutionDpi / 25.4m, 2 => 1, _ => ResolutionDpi };

    private bool TryBuild(out string zpl, out int width, out int height)
    {
        zpl = "";
        width = height = 0;
        string[] values = ((ComboBoxItem)Stock.SelectedItem).Tag is string preset
            ? preset.Split(',') : [widthEntry.Text, heightEntry.Text];
        int unit = ((ComboBoxItem)Stock.SelectedItem).Tag is string ? 0 : Units.SelectedIndex;

        bool Read(string text, out int value)
        {
            value = 0;
            if (!decimal.TryParse(text.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal size) ||
                size <= 0 || size > 30000)
                return false;

            decimal dots = Math.Round(size * DotsPerUnit(unit), MidpointRounding.AwayFromZero);
            if (dots is < 1 or > 30000)
                return false;
            value = (int)dots;
            return true;
        }

        if (!Read(values[0], out width) || !Read(values[1], out height))
            return false;
        int template = layoutStep ? Starter.SelectedIndex : 0;
        if (template > 0 && (width < 32 || height < 32))
            return false;

        zpl = LabelDesign.Build(width, height, ResolutionDpi, template);
        return true;
    }

    private void UpdatePreview()
    {
        StarterDetails.Text = Starter.SelectedIndex switch
        {
            1 => "Product name and SKU text with a Code 128 SKU barcode.",
            2 => "Asset ID text with a matching Code 128 barcode.",
            3 => "Recipient, address, and reference fields.",
            _ => "Start with empty stock and place fields in the designer."
        };

        if (!TryBuild(out string zpl, out int width, out int height))
        {
            WizardPaper.Children.Clear();
            StockSummary.Text = "";
            WizardMessage.Text = layoutStep ? "This starter needs at least 32 × 32 dots." :
                "Enter a width and height between 1 and 30,000 dots in the selected units.";
            NextButton.IsEnabled = false;
            return;
        }

        WizardMessage.Text = "";
        NextButton.IsEnabled = true;
        LabelPreview.Draw(WizardPaper, Zpl.ReadLabels(zpl)[0].Commands, width, height, PreviewValues);
        StockSummary.Text = $"{width} × {height} dots · {ResolutionDpi} DPI";
    }
}
