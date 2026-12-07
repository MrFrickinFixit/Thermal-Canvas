# Release Instructions for Thermal Canvas 1.0.1

This document provides step-by-step instructions to complete the release of Thermal Canvas 1.0.1 to the GitHub repository.

## Prerequisites

- Git command line or Git GUI client installed
- Access to the GitHub repository: https://github.com/MrFrickinFixit/Thermal-Canvas
- Completed version updates (all files have been updated)

## Step 1: Verify All Changes Are Complete

All of the following files have been updated for version 1.0.1:

```
✅ ThermalCanvas/ThermalCanvas.csproj        - Version updated to 1.0.1
✅ README.md                                  - Version and documentation updated
✅ CHANGELOG.md                               - New file with detailed changelog
✅ HELP.md                                    - User guide updated with new features
✅ RELEASE_NOTES_1.0.1.md                     - GitHub release notes
✅ Release build                              - Verified successful at bin\Release\net8.0-windows\
```

## Step 2: Stage and Commit Changes

Open PowerShell or Command Prompt in the repository root and run:

```powershell
# Navigate to repository
cd C:\Users\bdiffenbaugh\source\repos\Thermal-Canvas

# Check status
git status

# Stage all changes
git add .

# Commit with descriptive message
git commit -m "Release v1.0.1: Add IP address history and connection management features"
```

### Commit Message Template

```
Release v1.0.1: Add IP address history and connection management features

- Add persistent IP address history (up to 20 recent connections)
- Add New and Edit buttons for Direct IP connection management
- Fix initialization order bug preventing saved connections from restoring
- Fix text visibility in connection dialog on dark background
- Improve ComboBox display to match Windows queue styling
- Update documentation with new features and comprehensive release guide
```

## Step 3: Create and Push Git Tag

```powershell
# Create annotated tag with release message
git tag -a v1.0.1 -m "Release version 1.0.1

Thermal Canvas 1.0.1 adds persistent IP address history for Direct IP printing,
improves connection management UI, and fixes critical initialization bugs.

Features:
- IP Address History with dropdown list (up to 20 recent)
- New Connection dialog for adding Direct IP printers
- Edit Connection button to modify saved connections
- Connections persist across application restarts

Bug Fixes:
- Fixed initialization order preventing saved connections from restoring
- Fixed text visibility on dark background in connection dialog
- Improved ComboBox styling to match Windows queue appearance

See CHANGELOG.md and RELEASE_NOTES_1.0.1.md for details."

# Push commits and tag to origin
git push origin master
git push origin v1.0.1
```

## Step 4: Publish Release on GitHub

1. Go to https://github.com/MrFrickinFixit/Thermal-Canvas/releases
2. Click "Create a new release"
3. Select the tag `v1.0.1` from the dropdown
4. Title: `Thermal Canvas 1.0.1`
5. Copy the contents of `RELEASE_NOTES_1.0.1.md` into the description
6. (Optional) Build and attach release artifacts:
   - Publish the application: `dotnet publish ThermalCanvas -c Release -r win-x64 --self-contained false`
   - Create archive: `Compress-Archive -Path "ThermalCanvas\bin\Release\net8.0-windows\win-x64\publish\*" -DestinationPath "ThermalCanvas-1.0.1-win-x64.zip"`
   - Upload zip file to the release

## Step 5: Publish Framework-Dependent Build (Optional)

For users without .NET 8 SDK, provide a standalone executable:

```powershell
# Publish the application
dotnet publish ThermalCanvas -c Release -r win-x64 --self-contained false

# Verify output
ls "ThermalCanvas\bin\Release\net8.0-windows\win-x64\publish\"

# Create distributable archive (PowerShell)
Compress-Archive -Path "ThermalCanvas\bin\Release\net8.0-windows\win-x64\publish\*" `
				 -DestinationPath "ThermalCanvas-1.0.1-win-x64.zip" `
				 -Force
```

## Step 6: Create Self-Contained Build (Optional for maximum compatibility)

For maximum compatibility without requiring .NET runtime:

```powershell
# Build self-contained executable (larger file size, but includes .NET runtime)
dotnet publish ThermalCanvas -c Release -r win-x64 --self-contained true

# Create archive
Compress-Archive -Path "ThermalCanvas\bin\Release\net8.0-windows\win-x64-sc\publish\*" `
				 -DestinationPath "ThermalCanvas-1.0.1-win-x64-standalone.zip" `
				 -Force
```

## Verification Checklist

Before considering the release complete:

```
[ ] All files have been updated with version 1.0.1
[ ] Release build compiles successfully
[ ] Git commit created with descriptive message
[ ] Tag v1.0.1 created and pushed to origin
[ ] GitHub release created with release notes
[ ] Release artifacts uploaded (if applicable)
[ ] Repository shows version 1.0.1 on master branch
[ ] Release is visible at https://github.com/MrFrickinFixit/Thermal-Canvas/releases
```

## Files Modified in This Release

### Source Code
- `ThermalCanvas/ThermalCanvas.csproj` - Version property

### Documentation
- `README.md` - Updated version, added comprehensive release checklist
- `CHANGELOG.md` - New file documenting all changes
- `HELP.md` - Added Direct IP Connection History section
- `RELEASE_NOTES_1.0.1.md` - New file for GitHub release

### Implementation Files (Already Updated)
- `ThermalCanvas/AddDirectIpDialog.xaml` - Dialog styling improvements
- `ThermalCanvas/AddDirectIpDialog.xaml.cs` - Add/Edit mode support
- `ThermalCanvas/MainWindow.xaml` - Edit button and improved styling
- `ThermalCanvas/MainWindow.xaml.cs` - Fixed initialization order
- `ThermalCanvas/MainWindow.DirectPrint.cs` - New EditConnection method
- `ThermalCanvas/AddressHistoryViewModel.cs` - IP history management
- `ThermalCanvas/IpAddressHistory.cs` - Persistent storage
- `ThermalCanvas/MainWindow.Workspace.cs` - History loading/restoration

## Post-Release Actions

After the GitHub release is published:

1. **Update Website/Documentation** (if applicable)
   - Update download links
   - Update feature list
   - Update version number

2. **Notify Users**
   - Post release announcement on appropriate channels
   - Share PayPal donation link: https://paypal.me/bdiffenbaugh

3. **Archive Release**
   - Keep backup of published binaries
   - Document any user feedback

4. **Plan Next Release**
   - Review GitHub issues and user feedback
   - Plan features for next version
   - Update project roadmap

## Troubleshooting

### Git Tag Already Exists
```powershell
# Delete local tag
git tag -d v1.0.1

# Delete remote tag
git push origin :refs/tags/v1.0.1

# Recreate tag
git tag -a v1.0.1 -m "Release version 1.0.1"
git push origin v1.0.1
```

### Need to Amend Commit
```powershell
# Make changes, then amend the last commit
git add .
git commit --amend --no-edit

# Force push (use with caution!)
git push origin master --force
```

### Release Not Visible on GitHub
- Wait a few seconds for GitHub to process
- Refresh the releases page
- Verify the tag was pushed: `git push origin v1.0.1`
- Check GitHub Actions for any deployment workflows

## Support

For detailed information, see:
- [CHANGELOG.md](CHANGELOG.md) - Complete version history
- [RELEASE_NOTES_1.0.1.md](RELEASE_NOTES_1.0.1.md) - User-facing release notes
- [HELP.md](HELP.md) - User guide with new features
- [README.md](README.md) - Build and packaging instructions
