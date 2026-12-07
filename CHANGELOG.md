# Changelog

All notable changes to Thermal Canvas are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.1] - 2024

### Added
- **IP Address History**: Thermal Canvas now saves and recalls recently used IP addresses and ports when connecting to printers via Direct IP mode.
  - Automatically saves up to 20 most recent connections
  - Dropdown list displays connections in reverse chronological order (most recent first)
  - Persistent storage survives application restarts
  - Stored in `%LOCALAPPDATA%\Thermal Canvas\ip_history.json`

- **Connection Management UI**:
  - **New** button to add new Direct IP connections via dialog
  - **Edit** button to modify existing saved connections
  - **Connect** button to establish or verify connection status
  - Dropdown displays saved connections with real-time selection

### Fixed
- Fixed initialization order bug that prevented saved IP addresses from being restored on application startup
- Fixed text visibility in Direct IP connection dialog on dark background
- Improved ComboBox display formatting to match Windows queue printer styling

### Changed
- IP Address and Port are now managed together as a single connection entry (IP:Port format)
- Connection dialog now shows "Add Connection" or "Update Connection" based on context

## [1.0.0] - Initial Release

### Added
- Native Windows label designer for ZPL-compatible printers
- Side-by-side ZPL editor and live preview
- Visual toolbox for placing text, shapes, barcodes, and logos
- Template variable support with `{{VARIABLE_NAME}}` placeholders
- Print through Windows queue or direct TCP connection
- Save output as PDF, ZPL, or PRN files
- Workspace persistence (layout, zoom, printer preferences)
- Multi-label file support with navigation controls
- Searchable ZPL command reference
- Label wizard for common sizes and configurations
