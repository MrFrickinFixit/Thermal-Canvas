using System;
using System.IO;
using System.Text.Json;

namespace ThermalCanvas;

internal sealed record WorkspaceLayout(double Left, double Top, double Width, double Height, bool Maximized,
    double Source, double Preview, double Inspector, double Zoom, int InspectorTab)
{
    public bool UseDirectIp { get; init; }
    public bool PrintToFile { get; init; }
    public string? PrinterAddress { get; init; }
    public string? PrinterPort { get; init; }
    public string? PrinterQueue { get; init; }
    public bool? AutoFitPreview { get; init; }
    public bool? ShowCommandRail { get; init; }

    public static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Thermal Canvas", "workspace.json");

    public static WorkspaceLayout? Read(string path)
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<WorkspaceLayout>(File.ReadAllText(path)) : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public void Write(string path)
    {
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(temporary, JsonSerializer.Serialize(this));
            File.Move(temporary, path, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(temporary); }
            catch (Exception cleanupError) when (cleanupError is IOException or UnauthorizedAccessException) { }
        }
    }
}
