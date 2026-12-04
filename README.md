# Thermal Canvas

Thermal Canvas is a native Windows label designer for ZPL-compatible printers. Edit ZPL side by side with a live preview, build labels with a visual toolbox, and print through a Windows queue or by connecting directly to the printer's IP address.

**Version 1.0.0** · [User guide](HELP.md)

## Free to use

Thermal Canvas is free to use. Donations are optional and help support continued development.

[Support Thermal Canvas on PayPal](https://www.paypal.com/qrcodes/p2pqrc/3632MWNEWV62Q)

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

Package the full contents of `ThermalCanvas/bin/Release/net8.0-windows/win-x64/publish/` together. Update the `Version` property in [ThermalCanvas.csproj](ThermalCanvas/ThermalCanvas.csproj) and the release version above when preparing a new release.

## Preview coverage

The local renderer approximates printer fonts and supports a subset of ZPL. QR codes and some extended barcode modes appear as placeholders in the preview. PDF export reports commands it cannot draw. Raw printer output still sends the resolved ZPL for the printer to interpret. See the [user guide](HELP.md) for supported workflows and troubleshooting.
