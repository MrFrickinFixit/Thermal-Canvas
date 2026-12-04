using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ThermalCanvas;

public partial class MainWindow
{
    private sealed record CommandReference(string Code, string Name, string Description, string Syntax);

    private static readonly CommandReference[] CommandCatalog =
    [
        new("^XA", "Start label", "Begins a label format.", "^XA"),
        new("^XZ", "End label", "Closes the current label format.", "^XZ"),
        new("^FO", "Field origin", "Positions a field relative to the label home.", "^FOx,y"),
        new("^FT", "Typeset position", "Positions a text field by its baseline or sets a typeset origin for another field.", "^FTx,y"),
        new("^A0", "Scalable font", "Sets the field orientation and character height and width in dots.", "^A0o,h,w"),
        new("^CF", "Default font", "Sets the default font and dimensions for following fields.", "^CFf,h,w"),
        new("^FD", "Field data", "Supplies the text or barcode data. Use {{NAME}} to insert a template variable.", "^FDdata"),
        new("^FS", "Field separator", "Ends the current field.", "^FS"),
        new("^FB", "Text block", "Sets a block width, line count, line spacing, alignment, and hanging indent.", "^FBwidth,lines,spacing,alignment,indent"),
        new("^FH", "Hex escapes", "Enables hexadecimal byte escapes in field data.", "^FHindicator"),
        new("^GB", "Box or rule", "Draws a box or a horizontal or vertical rule.", "^GBwidth,height,stroke,color,rounding"),
        new("^GC", "Circle", "Draws a circle using a diameter, stroke width, and color.", "^GCdiameter,stroke,color"),
        new("^GE", "Ellipse", "Draws an ellipse using a width, height, stroke width, and color.", "^GEwidth,height,stroke,color"),
        new("^GF", "Embedded graphic", "Embeds bitmap data directly in the label.", "^GFtype,bytes,total,rowBytes,data"),
        new("^BY", "Barcode defaults", "Sets module width, wide-to-narrow ratio, and default barcode height.", "^BYwidth,ratio,height"),
        new("^BC", "Code 128", "Creates a Code 128 barcode from the following field data.", "^BCorientation,height,text,above,check,mode"),
        new("^B3", "Code 39", "Creates a Code 39 barcode from the following field data.", "^B3orientation,check,height,text,above"),
        new("^BQ", "QR code", "Creates a QR code using a model and magnification.", "^BQorientation,model,magnification"),
        new("^PW", "Print width", "Sets the print width in dots.", "^PWwidth"),
        new("^LL", "Label length", "Sets the label length in dots.", "^LLlength"),
        new("^LH", "Label home", "Offsets the origin used by fields.", "^LHx,y"),
        new("^LS", "Label shift", "Shifts the label horizontally.", "^LShorizontal"),
        new("^LT", "Label top", "Adjusts the vertical print position.", "^LTvertical"),
        new("^FW", "Field orientation", "Sets the default orientation for subsequent fields.", "^FWorientation"),
        new("^PQ", "Print quantity", "Sets the number of copies and optional print intervals.", "^PQquantity,pause,replicates,override"),
        new("^CI", "Character encoding", "Selects the printer character encoding. Use 28 for UTF-8.", "^CI28"),
        new("^FX", "Comment", "Adds a comment to the source without printing it.", "^FXcomment^FS")
    ];

    private void InitializeGuides()
    {
        CommandList.ItemsSource = CommandCatalog;
        EditorGutter.Attach(Editor);
        HorizontalRuler.Attach(Paper, PreviewScroll, false);
        VerticalRuler.Attach(Paper, PreviewScroll, true);
    }

    private void ToggleCommandRail(object sender, RoutedEventArgs e) =>
        CommandRail.Visibility = CommandRail.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;

    private void FilterCommands(object sender, TextChangedEventArgs e)
    {
        if (CommandList is null)
            return;

        string filter = CommandSearch.Text.Trim();
        CommandList.ItemsSource = CommandCatalog.Where(command =>
            command.Code.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
            command.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    private void CommandPicked(object sender, SelectionChangedEventArgs e)
    {
        if (CommandList.SelectedItem is CommandReference command)
            DisplayCommand(command);
    }

    private void SourceCaretChanged(object sender, RoutedEventArgs e)
    {
        if (!ready || Editor.Text.Length < 3)
            return;

        string source = Editor.Text;
        int index = Math.Min(Editor.SelectionStart, source.Length - 1);
        int offset = source.LastIndexOf('^', index);
        if (offset < 0 || offset + 3 > source.Length)
            return;

        string code = source.Substring(offset, 3);
        var command = CommandCatalog.FirstOrDefault(item => item.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
        if (command is null && ZplProperties.IsFont(code.ToUpperInvariant()))
            command = CommandCatalog.First(item => item.Code == "^A0");
        if (command is not null)
            DisplayCommand(command);
    }

    private void DisplayCommand(CommandReference command)
    {
        CommandHeading.Text = $"{command.Code}  {command.Name}";
        CommandDescription.Text = command.Description;
        CommandSyntax.Text = command.Syntax;
        CommandHelp.Visibility = Visibility.Visible;
    }
}
