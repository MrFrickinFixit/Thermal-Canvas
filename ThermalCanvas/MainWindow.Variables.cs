using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace ThermalCanvas;

public partial class MainWindow
{
    private sealed record VariableField(int Index, string Label);
    private bool updatingVariableTarget;

    private readonly Dictionary<string, string> variableValues = new(StringComparer.Ordinal);
    private readonly Dictionary<string, TextBox> variableInputs = new(StringComparer.Ordinal);
    private readonly List<string> variableCreationOrder = [];
    private readonly HashSet<string> seenVariables = new(StringComparer.Ordinal);
    private string[] variableNames = [];
    private bool variablesNeedRefresh = true;

    private void ResetVariables()
    {
        variableValues.Clear();
        variableCreationOrder.Clear();
        seenVariables.Clear();
        variablesNeedRefresh = true;
        NewVariableName.Clear();
        NewVariableValue.Clear();
    }

    private void RefreshVariables(IReadOnlyList<ZplLabel> labels)
    {
        string[] discovered = TemplateVariables.Find(labels);
        foreach (string name in discovered)
        {
            if (seenVariables.Add(name))
                variableCreationOrder.Add(name);
        }

        var present = discovered.ToHashSet(StringComparer.Ordinal);
        string[] names = variableCreationOrder.Where(present.Contains).ToArray();
        if (!variablesNeedRefresh && variableNames.SequenceEqual(names))
            return;

        variablesNeedRefresh = false;
        variableNames = names;
        VariableValuesHeading.Text = $"Variable values ({names.Length})";
        variableInputs.Clear();
        VariableRows.Children.Clear();
        if (names.Length == 0)
        {
            AddHint(VariableRows, "Add a variable to the selected field or type {{NAME}} in any ^FD field.");
            return;
        }

        foreach (string name in names)
        {
            var input = new TextBox
            {
                Text = variableValues.GetValueOrDefault(name, ""),
                Margin = new Thickness(0, 0, 0, 6)
            };
            variableInputs.Add(name, input);
            System.Windows.Automation.AutomationProperties.SetName(input, $"Value for {name}");
            VariableRows.Children.Add(new Label { Content = $"Value for {name}", Target = input, Padding = new Thickness(0, 3, 0, 2) });
            VariableRows.Children.Add(input);
            input.TextChanged += (_, _) =>
            {
                variableValues[name] = input.Text;
                if (!TemplateVariables.IsValue(input.Text))
                    Status.Text = $"{name} cannot contain ^, ~, or control characters.";
                else
                    Status.Text = "";
                PreviewSettingsChanged(input, new RoutedEventArgs());
            };
        }
    }

    private void RefreshVariableTargets()
    {
        updatingVariableTarget = true;
        try
        {
            VariableTarget.ItemsSource = fields.Select((field, index) => (field, index))
                .Where(item => item.field.Drawable.Code == "^FD")
                .Select(item =>
                {
                    string data = item.field.Drawable.Arguments.Trim();
                    if (data.Length > 24)
                        data = data[..24] + "…";
                    return new VariableField(item.index, $"{item.field}  {data}");
                }).ToArray();
        }
        finally
        {
            updatingVariableTarget = false;
        }

        SyncVariableTarget();
    }

    private void SyncVariableTarget()
    {
        updatingVariableTarget = true;
        try
        {
            VariableTarget.SelectedItem = VariableTarget.Items.OfType<VariableField>()
                .FirstOrDefault(field => field.Index == selectedField);
        }
        finally
        {
            updatingVariableTarget = false;
        }
    }

    private void VariableTargetPicked(object sender, SelectionChangedEventArgs e)
    {
        if (!ready || updatingVariableTarget || VariableTarget.SelectedItem is not VariableField target)
            return;

        EnsureCurrentPreview();
        SelectField(target.Index < fields.Count && fields[target.Index].Drawable.Code == "^FD" ? target.Index : -1);
    }

    private void AddVariableOnEnter(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None)
            return;

        e.Handled = true;
        AddVariableToField(sender, e);
    }

    private void AddVariableToField(object sender, RoutedEventArgs e)
    {
        EnsureCurrentPreview();
        if (SelectedField?.Drawable is not { Code: "^FD" } field)
        {
            Status.Text = "Select a text or barcode field to insert a variable.";
            return;
        }

        string name = NewVariableName.Text.Trim();
        if (!TemplateVariables.IsName(name))
        {
            Status.Text = "Start the variable name with a letter or underscore. Use letters, digits, underscores, periods, or hyphens.";
            NewVariableName.Focus();
            return;
        }

        string initialValue = NewVariableValue.Text;
        if (!TemplateVariables.IsValue(initialValue))
        {
            Status.Text = $"{name} cannot contain ^, ~, or control characters.";
            NewVariableValue.Focus();
            return;
        }

        if (!string.IsNullOrWhiteSpace(initialValue))
            variableValues[name] = initialValue;

        if (seenVariables.Add(name))
            variableCreationOrder.Add(name);

        variablesNeedRefresh = true;
        bool alreadyInField = TemplateVariables.NamesInField(field.Arguments).Contains(name, StringComparer.Ordinal);
        if (alreadyInField)
            RenderPreview();
        else
            EditSource([new(field.Offset + field.Length, 0, "{{" + name + "}}")]);

        NewVariableName.Clear();
        NewVariableValue.Clear();
        if (string.IsNullOrWhiteSpace(variableValues.GetValueOrDefault(name)))
        {
            ShowVariableValue(name);
            Status.Text = $"Enter a value for {name}.";
        }
        else if (alreadyInField)
        {
            ShowVariableValue(name);
            Status.Text = $"The selected field already uses {name}.";
        }
        else
        {
            NewVariableName.Focus();
            Status.Text = $"Inserted {{{{{name}}}}}.";
        }
    }

    private void ShowVariableValue(string name)
    {
        InspectorTabs.SelectedItem = VariablesTab;
        // Wait for the selected tab's content to join the visual tree.
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (InspectorTabs.SelectedItem == VariablesTab && variableInputs.TryGetValue(name, out TextBox? input))
            {
                input.BringIntoView();
                input.Focus();
                input.SelectAll();
            }
        });
    }

    private bool TryPreparePrint(string source, IReadOnlyList<ZplLabel> labels, out string payload)
    {
        payload = source;
        string[] names = TemplateVariables.Find(labels);
        string[] missing = names.Where(name => !variableValues.TryGetValue(name, out string? value) || string.IsNullOrWhiteSpace(value)).ToArray();
        string[] invalid = names.Where(name => variableValues.TryGetValue(name, out string? value) && !TemplateVariables.IsValue(value)).ToArray();
        if (missing.Length > 0 || invalid.Length > 0)
        {
            var messages = new List<string>();
            if (missing.Length > 0)
                messages.Add("Enter values for " + string.Join(", ", missing) + ".");
            if (invalid.Length > 0)
                messages.Add("Remove ^, ~, and control characters from " + string.Join(", ", invalid) + ".");
            Status.Text = string.Join(" ", messages);
            RefreshVariables(labels);
            ShowVariableValue(missing.FirstOrDefault() ?? invalid[0]);
            return false;
        }

        if (names.Length > 0)
            payload = TemplateVariables.ExpandDocument(source, labels, variableValues);
        return true;
    }
}

