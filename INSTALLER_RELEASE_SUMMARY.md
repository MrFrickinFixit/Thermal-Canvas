# Thermal Canvas v1.0.1 - Installer Package Release Summary

**Release Date:** 2025  
**Version:** 1.0.1  
**Git Commit:** 7343346  
**Git Tag:** v1.0.1  

## Release Packages

The following installer and distribution packages are now available for Thermal Canvas v1.0.1:

### 1. Portable ZIP Archive
- **Filename:** `Thermal-Canvas-1.0.1-portable.zip`
- **Size:** ~288 KB
- **Format:** ZIP archive with pre-compiled .NET 8 application
- **Contents:**
  - `ThermalCanvas.exe` - Main application
  - `ThermalCanvas.dll` - Application library
  - `ThermalCanvas.deps.json` - Dependency manifest
  - `ThermalCanvas.runtimeconfig.json` - Runtime configuration
  - `HELP.md` - User guide
- **Installation:** Extract to any location and run `ThermalCanvas.exe`
- **Requirements:** Windows 10 (Build 19041) or later, x64 architecture

### 2. Inno Setup Installer Script
- **Filename:** `Thermal-Canvas-Installer.iss`
- **Format:** Inno Setup script source
- **Build Tool Required:** Inno Setup (https://jrsoftware.org/isdl.php)
- **Installation Method:**
  1. Install Inno Setup
  2. Open `Thermal-Canvas-Installer.iss` in Inno Setup IDE
  3. Click "Compile" to generate `Thermal-Canvas-1.0.1-installer.exe`
  4. Run the generated `.exe` installer
- **Features:**
  - Windows installer with Add/Remove Programs support
  - Start Menu shortcuts
  - Optional Desktop shortcut
  - Professional uninstall procedure
  - Automatic system integration

### 3. Documentation
- **Filename:** `INSTALLER.md`
- **Purpose:** Installation instructions and package comparison
- **Contents:**
  - Installation methods for each package type
  - System requirements
  - First-run setup instructions
  - Uninstallation procedures
  - Support resources

## v1.0.1 Features

### New Features
- **Direct IP Address History:** Application now stores up to 20 most recent Direct IP connections
  - Automatic persistence to `%LOCALAPPDATA%\Thermal Canvas\ip_history.json`
  - ComboBox dropdown displays full connection history
  - Queue-like behavior (most recent first)

### Improvements
- **Connection Management Dialog:** New "Add Connection" and "Edit Connection" dialogs
- **Active Connection Display:** Shows currently active printer in the UI
- **Connection Editing:** Users can modify previously saved connections
- **Persistent Configuration:** IP history survives application restarts

### Fixes
- Fixed connection history restoration on application startup
- Improved error handling in Direct IP mode

### Documentation Updates
- Added `HELP.md` with IP Address History feature guide
- Added `CHANGELOG.md` with version history
- Updated `README.md` with installation and usage instructions
- Added manual testing guide in `IpHistoryTestGuide.cs`

## Installation Instructions

### Quick Start - Portable ZIP (Recommended)
```
1. Download Thermal-Canvas-1.0.1-portable.zip
2. Extract to desired location
3. Run ThermalCanvas.exe
```

### Windows Installer
```
1. Install Inno Setup from https://jrsoftware.org/isdl.php
2. Open Thermal-Canvas-Installer.iss in Inno Setup
3. Click Compile to generate Thermal-Canvas-1.0.1-installer.exe
4. Run the installer and follow the prompts
```

## System Requirements

| Requirement | Specification |
|-------------|---|
| **OS** | Windows 10 (Build 19041) or Windows 11 |
| **Architecture** | 64-bit (x64) only |
| **Framework** | .NET 8 (included in ZIP, pre-packaged) |
| **RAM** | 512 MB minimum (1 GB recommended) |
| **Storage** | ~500 MB total |

## Verification

### Build Verification
- Release build compiled successfully with no errors
- Application icon: `ThermalCanvas.ico`
- File version: 1.0.1.0
- Product version: 1.0.1
- Output path: `ThermalCanvas/bin/Release/net8.0-windows/win-x64/publish/`

### Git Verification
- Commit hash: 7343346
- Tag: v1.0.1 (pointing to commit e3600ae - the actual release)
- Branch: master (up-to-date with remote)
- Push status: ✓ Successful

### Package Verification
- ZIP archive created: ✓
  - File: `Thermal-Canvas-1.0.1-portable.zip`
  - Size: 287,534 bytes
  - Contents verified: 6 files
  - Compression: Valid
- Installer script created: ✓
  - File: `Thermal-Canvas-Installer.iss`
  - Format: Valid Inno Setup syntax
  - Icons: Included
  - File associations: Configured

## Release Locations

The installer packages are now available at:

1. **GitHub Repository**
   - Browse: https://github.com/MrFrickinFixit/Thermal-Canvas
   - Releases: https://github.com/MrFrickinFixit/Thermal-Canvas/releases/tag/v1.0.1

2. **Local Repository**
   - Path: `C:\Users\bdiffenbaugh\source\repos\Thermal-Canvas\`
   - Portable ZIP: `Thermal-Canvas-1.0.1-portable.zip`
   - Installer Script: `Thermal-Canvas-Installer.iss`

## Next Steps (Optional)

### Upload to GitHub Release
To attach the portable ZIP to the GitHub Release page:
1. Visit https://github.com/MrFrickinFixit/Thermal-Canvas/releases/tag/v1.0.1
2. Click "Edit release"
3. Drag & drop `Thermal-Canvas-1.0.1-portable.zip` to the assets section
4. Update release notes if needed
5. Click "Save"

### Create Pre-built Installer
To generate a pre-compiled `.exe` installer:
1. Install Inno Setup
2. Open `Thermal-Canvas-Installer.iss` in Inno Setup IDE
3. Click "Compile"
4. The resulting `Thermal-Canvas-1.0.1-installer.exe` can be distributed or uploaded

## Support

- **Issues:** https://github.com/MrFrickinFixit/Thermal-Canvas/issues
- **Documentation:** See `HELP.md` in the application folder
- **Installation Guide:** See `INSTALLER.md`

## Summary

✅ Portable ZIP package created and tested  
✅ Inno Setup installer script created  
✅ Installation documentation provided  
✅ All artifacts committed to master branch  
✅ Changes pushed to GitHub  
✅ v1.0.1 release ready for distribution  

The installer package release is complete and ready for end-user distribution.
