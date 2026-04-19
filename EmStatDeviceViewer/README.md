# EmStat Device Viewer

A cross-platform .NET MAUI application for detecting and viewing EmStat electrochemistry device information.

## Features

- **Device Detection**: Scan for available EmStat devices connected to your system
- **Device Information Display**: View detailed information about connected devices including:
  - Serial Number
  - Device Type
  - Device Name
  - Firmware Version
  - Hardware Version
  - Device Capabilities

- **Cross-Platform Support**: Runs on iOS, Android, Windows, and macOS Catalyst

## Project Structure

```
EmStatDeviceViewer/
??? MainPage.xaml          # Main UI layout
??? MainPage.xaml.cs       # Main page logic and device handling
??? App.xaml               # Application root
??? App.xaml.cs            # Application class
??? AppShell.xaml          # Navigation shell
??? MauiProgram.cs         # MAUI configuration
??? Platforms/             # Platform-specific code
```

## Dependencies

- **PalmSens.Core** (v5.12.1624) - Core EmStat SDK
- **PalmSens.Core.Android** (v5.12.1610) - Android-specific SDK (Android only)
- **PalmSens.Core.Simplified** (local DLL reference) - Simplified SDK wrapper

## Build & Run

### Prerequisites

- .NET 9 SDK
- Visual Studio 2022 or later (or VS Code with .NET extensions)
- PalmSens SDK libraries configured

### Building

```bash
# Build the solution
dotnet build

# Build specific platform
dotnet build -f net9.0-android
dotnet build -f net9.0-ios
dotnet build -f net9.0-windows10.0.19041.0
dotnet build -f net9.0-maccatalyst
```

### Running

```bash
# Debug run on default platform
dotnet maui run

# Run on specific platform
dotnet maui run -f net9.0-android
dotnet maui run -f net9.0-ios
dotnet maui run -f net9.0-windows10.0.19041.0
```

## Usage

1. **Launch the Application**
   - Open EmStat Device Viewer on your target platform

2. **Scan for Devices**
   - Click the "Scan for Devices" button
   - The app will query all available EmStat devices connected via USB or COM ports

3. **View Device Details**
   - Select a device from the "Available Devices" list
   - Device information will be displayed in the "Device Information" section
   - Capabilities will be listed in the "Device Capabilities" section

4. **Manage Display**
   - **Clear Info**: Reset all displayed information
   - **Refresh**: Refresh information for the currently selected device

## Architecture

### UI Components

- **Device Connection Section**: Contains the scan button and connection status
- **Device Information Section**: Displays detailed device info (serial, type, versions)
- **Device Capabilities Section**: Shows available device features
- **Available Devices Section**: Lists all detected devices for selection

### Code Logic

- **OnScanDevicesClicked**: Initiates device scan using PalmSens SDK
- **DisplayDeviceInfo**: Populates UI with selected device information
- **SetupDeviceSelection**: Handles device selection from the list
- **OnClearClicked**: Resets the UI state
- **OnRefreshClicked**: Updates information for current device

## Error Handling

The application includes comprehensive error handling for:
- Device scanning failures
- Missing or unavailable device properties
- Connection issues
- Property retrieval failures

Errors are displayed both in status labels and popup alerts for user awareness.

## Platform-Specific Notes

### Android
- Requires `PalmSens.Core.Android` package
- USB or serial port connectivity depends on device drivers

### iOS/macOS
- May require additional configuration for USB device access
- Refer to iOS/macOS platform guidelines

### Windows
- Full support for USB and COM port devices
- Requires appropriate device drivers

## Troubleshooting

### No Devices Found
1. Ensure EmStat device is properly connected
2. Check device drivers are installed
3. Verify USB/COM port is not in use by other applications

### Properties Show "N/A"
1. Device may not support all properties
2. Check device firmware is up to date
3. Ensure proper SDK version compatibility

### Build Errors
1. Verify all NuGet packages are restored
2. Check PalmSens SDK DLL path in .csproj
3. Ensure .NET 9 SDK is installed

## Related Projects

- **PSSessionViewer**: Another .NET MAUI app for visualizing electrochemistry measurement data

## License

See parent project license

## Support

For issues with the PalmSens SDK, contact PalmSens support.
