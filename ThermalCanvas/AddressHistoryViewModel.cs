using System.Collections.ObjectModel;
using System.Linq;

namespace ThermalCanvas;

internal class AddressHistoryViewModel
{
    public ObservableCollection<string> Addresses { get; } = new();

    public void LoadFromHistory(IpAddressHistory? history)
    {
        Addresses.Clear();
        if (history != null)
        {
            foreach (var entry in history.Entries)
            {
                Addresses.Add(entry.ToString()); // Uses "IP:Port" format from IpAddressEntry.ToString()
            }
        }
    }

    public void AddAddress(string address, int port)
    {
        string entry = $"{address}:{port}";

        // Remove if already exists
        var existing = Addresses.FirstOrDefault(a => a == entry);
        if (existing != null)
        {
            Addresses.Remove(existing);
        }

        // Add to the front
        Addresses.Insert(0, entry);

        // Keep max 20
        while (Addresses.Count > 20)
        {
            Addresses.RemoveAt(Addresses.Count - 1);
        }
    }

    public void Clear()
    {
        Addresses.Clear();
    }

    /// <summary>
    /// Parses an entry in "IP:Port" format into separate IP and Port.
    /// </summary>
    public static bool TryParseEntry(string entry, out string ip, out int port)
    {
        ip = "";
        port = 0;

        int lastColon = entry.LastIndexOf(':');
        if (lastColon <= 0)
            return false;

        ip = entry.Substring(0, lastColon);
        string portStr = entry.Substring(lastColon + 1);

        return int.TryParse(portStr, out port) && port >= 1 && port <= 65535;
    }
}
