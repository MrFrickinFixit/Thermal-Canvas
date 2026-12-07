# Thermal Canvas 1.0.1 - Installer Packages

This document describes the available installation methods for Thermal Canvas 1.0.1.

## Option 1: Portable ZIP Archive (Recommended for Quick Start)

**File:** `Thermal-Canvas-1.0.1-portable.zip`

### Installation:
1. Download the ZIP file
2. Extract to any folder (e.g., `C:\Program Files\ThermalCanvas` or `C:\Users\YourName\Applications`)
3. Run `ThermalCanvas.exe`

### Advantages:
- No installation required
- No administrator privileges needed
- No registry modifications
- Can run from USB drive or network share
- Easy to uninstall (just delete the folder)

### Disadvantages:
- No automatic updates
- No Windows Start Menu shortcut (unless you create one manually)
- No automatic uninstall

## Option 2: Windows Installer (Requires Inno Setup)

**File:** `Thermal-Canvas-Installer.iss` (source script)

### Installation:
1. Download and install Inno Setup from https://jrsoftware.org/isdl.php
2. Open `Thermal-Canvas-Installer.iss` in Inno Setup
3. Click "Compile" to generate `Thermal-Canvas-1.0.1-installer.exe`
4. Run the generated `.exe` installer

### Advantages:
- Proper Windows installer with uninstall support
- Start Menu shortcuts
- Desktop shortcut (optional)
- Professional installation experience
- Automatic version detection

### Disadvantages:
- Requires Inno Setup to build
- Requires administrator privileges to install
- Modifies registry

### Pre-built Installer:
If a pre-built installer executable is available, you can run it directly without Inno Setup.

## Option 3: Manual Setup (Advanced)

### Installation:
1. Extract the portable ZIP to your desired location
2. Create a shortcut to `ThermalCanvas.exe`
3. Place the shortcut in `C:\Users\YourName\AppData\Roaming\Microsoft\Windows\Start Menu\Programs` for a Start Menu entry

## System Requirements

- **Operating System:** Windows 10 (Build 19041) or later, Windows 11
- **Architecture:** 64-bit (x64) only
- **Framework:** .NET 8 Runtime (pre-packaged in portable ZIP)
- **RAM:** Minimum 512 MB (1 GB recommended)
- **Storage:** ~500 MB for installation plus dependencies

## What's Included

Both packages contain:
- `ThermalCanvas.exe` - Main application executable
- `ThermalCanvas.dll` - Application library
- `ThermalCanvas.deps.json` - Dependency manifest
- `ThermalCanvas.runtimeconfig.json` - Runtime configuration
- `HELP.md` - User guide and manual testing instructions
- `README.md` - Project overview
- `CHANGELOG.md` - Version history

## First Run

1. Launch Thermal Canvas
2. The application will create configuration directories in `%LOCALAPPDATA%\Thermal Canvas\`
3. For printer functionality, ensure your printer is on the network and reachable
4. Use "Direct IP" mode to enter your printer's IP address and port (default: 9100)

## Uninstallation

**For Portable ZIP:**
- Simply delete the extraction folder
- Optionally delete `%LOCALAPPDATA%\Thermal Canvas\` to remove saved settings and history

**For Windows Installer:**
- Use Control Panel > Programs > Programs and Features
- Select "Thermal Canvas" and click "Uninstall"
- Configuration files in `%LOCALAPPDATA%\Thermal Canvas\` are preserved for reinstall

## Support

For issues, feature requests, or bug reports:
- Visit: https://github.com/MrFrickinFixit/Thermal-Canvas
- Open an issue on GitHub

## Version Information

- **Version:** 1.0.1
- **Release Date:** 2025
- **.NET Version:** .NET 8 (Windows x64)
- **Language:** C# 12

For detailed release notes, see `CHANGELOG.md`.
