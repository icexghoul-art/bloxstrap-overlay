# Bloxstrap - Roblox Bootstrapper

## Overview
Bloxstrap is a third-party replacement for the standard Roblox bootstrapper, providing additional useful features and improvements. This is a **Windows-only** WPF (Windows Presentation Foundation) desktop application written in C# targeting .NET 6.

## Recent Changes

### 2025-01-20: Added F7 Overlay Feature
- **New Feature**: Press F7 during gameplay to toggle an in-game overlay
- **Components Added**:
  - `GlobalKeyboardHook.cs`: Low-level Windows keyboard hook for F7 detection
  - `GameOverlay.xaml/.cs`: Semi-transparent overlay window displaying game information
  - `GameOverlayViewModel.cs`: ViewModel for binding activity data to overlay UI
  - Integration with existing `Watcher` class to enable/disable overlay when game is running
- **Display Information**: Game name, server location, session time, player count

## Project Architecture

### Technology Stack
- **Language**: C# .NET 6
- **UI Framework**: WPF (Windows Presentation Foundation)
- **UI Library**: Custom fork of WPF UI (Fluent design)
- **Platform**: Windows-only (requires Windows APIs)

### Key Components
- **Bootstrapper**: Handles Roblox client launching and updates
- **Watcher**: Monitors Roblox process and game activity
- **ActivityWatcher**: Parses Roblox log files to track game state
- **DiscordRichPresence**: Discord integration for showing game status
- **GlobalKeyboardHook**: System-wide hotkey detection (F7)
- **GameOverlay**: In-game overlay window (toggled with F7)

### Directory Structure
```
Bloxstrap/
├── AppData/              # Application data models
├── Integrations/         # External service integrations (Discord, Activity tracking, Keyboard hooks)
├── UI/
│   ├── Elements/         # WPF windows and user controls
│   │   ├── Overlay/      # Game overlay feature (NEW)
│   │   ├── Settings/     # Settings windows
│   │   └── ...
│   └── ViewModels/       # MVVM ViewModels
├── Utility/              # Helper utilities
└── ...
```

## Building the Project

### Requirements
- **Operating System**: Windows 10/11 (required for WPF)
- **.NET SDK**: .NET 6 SDK or later
- **IDE**: Visual Studio 2022 or JetBrains Rider (recommended)

### Build Instructions

#### On Windows (Local Development)
```bash
# Clone the repository with submodules
git clone --recursive https://github.com/bloxstraplabs/bloxstrap.git
cd bloxstrap

# Restore NuGet packages
dotnet restore

# Build the solution
dotnet build Bloxstrap.sln -c Release

# Run the application
dotnet run --project Bloxstrap/Bloxstrap.csproj
```

#### On Windows (Visual Studio)
1. Open `Bloxstrap.sln` in Visual Studio 2022
2. Restore NuGet packages (automatic)
3. Build → Build Solution (Ctrl+Shift+B)
4. Run → Start Debugging (F5)

### CI/CD Build (Windows-only)
This project **cannot be built or run on Linux/Replit** because WPF is Windows-only. For automated builds:

```yaml
# Example GitHub Actions workflow (.github/workflows/build.yml)
name: Build Bloxstrap
on: [push, pull_request]
jobs:
  build:
    runs-on: windows-latest
    steps:
      - uses: actions/checkout@v3
        with:
          submodules: recursive
      - uses: actions/setup-dotnet@v3
        with:
          dotnet-version: '6.0.x'
      - run: dotnet restore
      - run: dotnet build -c Release
      - run: dotnet publish -c Release -o ./publish
      - uses: actions/upload-artifact@v3
        with:
          name: bloxstrap-build
          path: ./publish
```

## Platform Limitations

### Why Windows-Only?
- **WPF Framework**: Windows Presentation Foundation is a Windows-specific UI framework
- **Windows APIs**: Uses native Windows APIs (user32.dll, kernel32.dll) for:
  - Global keyboard hooks
  - Process management
  - Window manipulation
- **Target Framework**: `net6.0-windows` (Windows-specific target)

### Cannot Run On
- ❌ Linux (including Replit environment)
- ❌ macOS
- ❌ Web browsers (not a web app)

### Workarounds for Non-Windows Development
- Use Windows VM or dual-boot
- Use GitHub Actions with `windows-latest` runner
- Remote development via Windows machine
- Windows Subsystem for Linux (WSL) with Windows GUI support

## User Preferences
- This project follows standard C# coding conventions
- Uses WPF MVVM pattern for UI architecture
- Integrates with existing Bloxstrap infrastructure (ActivityWatcher, Watcher, etc.)

## Testing the F7 Overlay Feature

### How to Test (Windows Only)
1. Build the project on Windows
2. Run Bloxstrap and launch a Roblox game
3. Once in-game, press **F7** to toggle the overlay
4. Overlay should appear showing:
   - Current game name
   - Server location/region
   - Session time
   - Player count
5. Press **F7** again to hide the overlay

### Troubleshooting
- If F7 doesn't work, check Windows permissions (admin rights may be needed for global hooks)
- Ensure the game is running (overlay only works when Roblox is active)
- Check Bloxstrap logs in `%localappdata%\Bloxstrap\Logs`

## License
MIT License - See LICENSE file for details
