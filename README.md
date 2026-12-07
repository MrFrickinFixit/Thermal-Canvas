# Thermal Canvas

Thermal Canvas is a native Windows label designer for ZPL-compatible printers. Edit ZPL side by side with a live preview, build labels with a visual toolbox, and print through a Windows queue or by connecting directly to the printer's IP address.

**Version 1.0.1** · [Changelog](CHANGELOG.md) · [User guide](HELP.md)

## Free to use

Thermal Canvas is free to use. Donations are optional and help support continued development.

[Support Thermal Canvas on PayPal](https://paypal.me/bdiffenbaugh)

## Features

- Start with the label wizard or open an existing ZPL or PRN file.
- Place and arrange text, shapes, barcodes, and monochrome logos. The designer writes changes back to the ZPL source.
- Reuse labels with variables such as `{{SERIAL}}` in text and barcode fields.
- Print raw ZPL through Windows or over TCP. Save a rendered PDF or resolved ZPL/PRN using **Print to file**.
- Keep workspace layout and printer preferences between sessions.

## Build and run

Use Windows with the .NET 8 SDK and Windows Desktop support installed. From the repository root, run:

```powershell
dotnet run --project ThermalCanvas
```

Build the Release executable:

```powershell
dotnet build ThermalCanvas -c Release
```

The executable is at `ThermalCanvas/bin/Release/net8.0-windows/ThermalCanvas.exe`. Running a framework-dependent build requires the .NET 8 Desktop Runtime.

## Package a release

Publish a framework-dependent Windows x64 build:

```powershell
dotnet publish ThermalCanvas -c Release -r win-x64 --self-contained false
```

Package the full contents of `ThermalCanvas/bin/Release/net8.0-windows/win-x64/publish/` together. Update the `Version` property in [ThermalCanvas.csproj](ThermalCanvas/ThermalCanvas.csproj) and the [changelog](CHANGELOG.md) when preparing a new release.

### Release checklist

1. Update version in `ThermalCanvas/ThermalCanvas.csproj`
   ```xml
   <Version>X.Y.Z</Version>
   ```

2. Update version and links in `README.md`
   ```markdown
   **Version X.Y.Z** · [Changelog](CHANGELOG.md) · [User guide](HELP.md)
   ```

3. Document changes in `CHANGELOG.md`
   - Add new section with version and date
   - Categorize changes (Added, Fixed, Changed, Removed)
   - Follow [Keep a Changelog](https://keepachangelog.com/) format

4. Build Release configuration
   ```powershell
   dotnet build ThermalCanvas -c Release
   ```

5. Run automated tests (if available)
   ```powershell
   dotnet test
   ```

6. Publish Release build
   ```powershell
   dotnet publish ThermalCanvas -c Release -r win-x64 --self-contained false
   ```

7. Verify published files
   - Check `ThermalCanvas/bin/Release/net8.0-windows/win-x64/publish/`
   - Should contain: `ThermalCanvas.exe`, `ThermalCanvas.dll`, and all runtime dependencies

8. Create installer or archive
   - For MSI installer: use [WiX Toolset](https://wixtoolset.org/) with the publish output
   - For portable: zip the entire `publish/` directory
   - For GitHub release: attach executable or archive to the release tag

9. Publish to repository
   - Create git tag: `git tag v1.0.1`
   - Push tag: `git push origin v1.0.1`
   - Create GitHub release with changelog summary and download link

## Preview coverage

The local renderer approximates printer fonts and supports a subset of ZPL. QR codes and some extended barcode modes appear as placeholders in the preview. PDF export reports commands it cannot draw. Raw printer output still sends the resolved ZPL for the printer to interpret. See the [user guide](HELP.md) for supported workflows and troubleshooting.
