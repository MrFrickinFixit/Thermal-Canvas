using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace ThermalCanvas;

internal sealed record IpAddressEntry(string Address, int Port)
{
    public override string ToString() => $"{Address}:{Port}";
}

internal sealed class IpAddressHistory
{
    private static readonly int MaxEntries = 20;
    private List<IpAddressEntry> entries = [];

    public IReadOnlyList<IpAddressEntry> Entries => entries.AsReadOnly();

    public static string HistoryPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Thermal Canvas", "ip_history.json");

    public void AddEntry(string address, int port)
    {
        var entry = new IpAddressEntry(address, port);

        // Remove if already exists (will add it back at the front)
        entries.RemoveAll(e => e.Address == address && e.Port == port);

        // Add at the beginning (most recent first)
        entries.Insert(0, entry);

        // Trim to max entries
        if (entries.Count > MaxEntries)
            entries = entries.Take(MaxEntries).ToList();
    }

    public static IpAddressHistory? Read(string path)
    {
        try
        {
            if (!File.Exists(path))
                return new IpAddressHistory();

            var data = JsonSerializer.Deserialize<IpAddressHistoryData>(File.ReadAllText(path));
            var history = new IpAddressHistory();
            if (data?.Entries != null)
            {
                history.entries = new List<IpAddressEntry>(data.Entries);
            }
            return history;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return new IpAddressHistory();
        }
    }

    public void Write(string path)
    {
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var data = new IpAddressHistoryData { Entries = entries };
            File.WriteAllText(temporary, JsonSerializer.Serialize(data));
            File.Move(temporary, path, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(temporary); }
            catch (Exception cleanupError) when (cleanupError is IOException or UnauthorizedAccessException) { }
        }
    }

    private sealed class IpAddressHistoryData
    {
        public List<IpAddressEntry>? Entries { get; set; }
    }
}
