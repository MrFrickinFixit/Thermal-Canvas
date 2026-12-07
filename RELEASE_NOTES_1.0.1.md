# Thermal Canvas 1.0.1 Release Notes

**Release Date:** December 7, 2024

## Summary

Thermal Canvas 1.0.1 adds persistent IP address history for Direct IP printing, improves connection management, and fixes critical initialization bugs that prevented saved connections from being restored on startup.

## What's New in 1.0.1

### ✨ IP Address History
- Automatically saves up to 20 recent IP addresses and ports
- Quick access to previously used connections via dropdown menu
- Most recently used connections appear first in the list
- Connections persist across application restarts
- Stored securely in `%LOCALAPPDATA%\Thermal Canvas\ip_history.json`

### 🎯 Connection Management
- **New Connection** button opens a dialog to add new Direct IP connections
- **Edit Connection** button allows modifying existing saved connections
- **Connect** button verifies connection status to the printer
- Dropdown displays all saved connections in an easy-to-read format

### 🐛 Bug Fixes
- **Fixed initialization order**: Saved IP addresses now correctly restore on application startup
- **Fixed text visibility**: Dialog text is now visible on the dark background
- **Improved dropdown styling**: Matches Windows printer queue appearance for consistency

## System Requirements

- Windows 10 or later
- .NET 8 Desktop Runtime (or .NET 8 SDK for development builds)
- ZPL-compatible printer (optional, for printing)

## Installation

1. Download `ThermalCanvas-1.0.1-win-x64.zip` from the releases page
2. Extract the archive to your desired location
3. Run `ThermalCanvas.exe`

For framework-dependent deployment, ensure the .NET 8 Desktop Runtime is installed on the target system.

## User Guide Updates

New features related to Direct IP connection management are documented in [HELP.md](../HELP.md):
- Look for the **Direct IP Connection History** section under "Print or save output"
- Describes using **New**, **Edit**, and the connection dropdown

## Technical Details

- **Build:** `dotnet build ThermalCanvas -c Release`
- **Publish:** `dotnet publish ThermalCanvas -c Release -r win-x64 --self-contained false`
- **Version:** 1.0.1 (assembly version 1.0.1.0)
- **.NET Target:** net8.0-windows

## Breaking Changes

None. This is a backward-compatible patch release.

## Known Limitations

- Preview renderer does not support QR codes (use raw printer output or compatible printer)
- Some extended ZPL commands appear as placeholders in the preview
- PDF export is limited to supported commands (see user guide)

## Feedback & Support

For bug reports, feature requests, or questions:
- Open an issue on [GitHub Issues](https://github.com/MrFrickinFixit/Thermal-Canvas/issues)
- Review the [user guide](../HELP.md) for troubleshooting
- Check [CHANGELOG.md](../CHANGELOG.md) for detailed changes

## Donations

Thermal Canvas is free to use. Consider supporting continued development:
[PayPal Donations](https://paypal.me/bdiffenbaugh)

---

**Previous Release:** [Version 1.0.0](https://github.com/MrFrickinFixit/Thermal-Canvas/releases/tag/v1.0.0)
