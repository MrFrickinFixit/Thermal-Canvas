; Thermal Canvas 1.0.1 Installer Script for Inno Setup
; This script creates a Windows installer for Thermal Canvas
; 
; To use this:
; 1. Download and install Inno Setup from https://jrsoftware.org/isdl.php
; 2. Open this file in Inno Setup
; 3. Click Compile to create the installer

[Setup]
AppName=Thermal Canvas
AppVersion=1.0.1
AppPublisher=MrFrickinFixit
AppPublisherURL=https://github.com/MrFrickinFixit/Thermal-Canvas
AppSupportURL=https://github.com/MrFrickinFixit/Thermal-Canvas/issues
DefaultDirName={autopf}\ThermalCanvas
DefaultGroupName=Thermal Canvas
OutputDir=.
OutputBaseFilename=Thermal-Canvas-1.0.1-installer
SetupIconFile=ThermalCanvas\Assets\ThermalCanvas.ico
Compression=lzma2
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64
ArchitecturesAllowed=x64
MinVersion=10.0.19041

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Files]
Source: "ThermalCanvas\bin\Release\net8.0-windows\win-x64\publish\ThermalCanvas.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "ThermalCanvas\bin\Release\net8.0-windows\win-x64\publish\ThermalCanvas.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "ThermalCanvas\bin\Release\net8.0-windows\win-x64\publish\ThermalCanvas.deps.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "ThermalCanvas\bin\Release\net8.0-windows\win-x64\publish\ThermalCanvas.runtimeconfig.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "ThermalCanvas\bin\Release\net8.0-windows\win-x64\publish\HELP.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "HELP.md"; DestDir: "{app}"; DestName: "User Guide.txt"; Flags: ignoreversion
Source: "README.md"; DestDir: "{app}"; DestName: "README.txt"; Flags: ignoreversion
Source: "CHANGELOG.md"; DestDir: "{app}"; DestName: "CHANGELOG.txt"; Flags: ignoreversion

[Icons]
Name: "{group}\Thermal Canvas"; Filename: "{app}\ThermalCanvas.exe"; IconFilename: "{app}\ThermalCanvas.ico"; WorkingDir: "{app}"
Name: "{group}\User Guide"; Filename: "{app}\User Guide.txt"
Name: "{group}\Uninstall Thermal Canvas"; Filename: "{uninstallexe}"
Name: "{commondesktop}\Thermal Canvas"; Filename: "{app}\ThermalCanvas.exe"; IconFilename: "{app}\ThermalCanvas.ico"; WorkingDir: "{app}"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Run]
Filename: "{app}\ThermalCanvas.exe"; Description: "{cm:LaunchProgram,Thermal Canvas}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: dirifempty; Name: "{app}"
Type: dirifempty; Name: "{commonappdata}\Thermal Canvas"
