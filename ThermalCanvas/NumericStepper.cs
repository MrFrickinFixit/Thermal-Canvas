using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace ThermalCanvas;

internal sealed class NumericStepper : Grid
{
    private readonly TextBox entry;
    private readonly decimal minimum;
    private readonly decimal maximum;
    private readonly decimal increment;

    public NumericStepper(decimal minimum, decimal maximum, decimal increment, string name)
    {
        this.minimum = minimum;
        this.maximum = maximum;
        this.increment = increment;

        ColumnDefinitions.Add(new ColumnDefinition());
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(27) });
        entry = new TextBox { VerticalContentAlignment = VerticalAlignment.Center };
        System.Windows.Automation.AutomationProperties.SetName(entry, name);
        entry.PreviewKeyDown += OnKeyDown;
        Children.Add(entry);

        var arrows = new Grid();
        arrows.RowDefinitions.Add(new RowDefinition());
        arrows.RowDefinitions.Add(new RowDefinition());
        SetColumn(arrows, 1);
        Children.Add(arrows);
        AddArrow(arrows, 0, "▲", 1, "Increase " + name);
        AddArrow(arrows, 1, "▼", -1, "Decrease " + name);
    }

    public TextBox Input => entry;

    public string Text
    {
        get => entry.Text;
        set => entry.Text = value;
    }

    private void AddArrow(Grid panel, int row, string glyph, int direction, string name)
    {
        var button = new RepeatButton
        {
            Content = glyph, FontSize = 8, Padding = new Thickness(0), Margin = new Thickness(0),
            MinHeight = 12, Focusable = false
        };
        System.Windows.Automation.AutomationProperties.SetName(button, name);
        button.Click += (_, _) => Step(direction);
        SetRow(button, row);
        panel.Children.Add(button);
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Up or Key.Down) || Keyboard.Modifiers != ModifierKeys.None)
            return;

        Step(e.Key == Key.Up ? 1 : -1);
        e.Handled = true;
    }

    private void Step(int direction)
    {
        string value = Text.Trim();
        bool valid = decimal.TryParse(value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out decimal current);
        decimal next = valid ? Math.Clamp(current, minimum, maximum) + direction * increment : minimum;
        Text = Math.Clamp(next, minimum, maximum).ToString(CultureInfo.InvariantCulture);
    }
}
