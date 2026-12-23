# Sotto for Windows

A teleprompter for Windows. The overlay sits at the top of the chosen display or floats where you place it. The tray icon holds the menu, and Settings edits scripts and playback.

## Download

A self-contained `Sotto.exe` for 64-bit Windows is on the [Releases](https://github.com/dimension-drifter/sotto/releases) page. Download that file and run it. A separate .NET install is not required.

Windows may say the publisher is unknown because the file is unsigned.

## Build

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), then from this folder:

```
dotnet build -c Release
```

The executable lands in `bin\Release\net10.0-windows\Sotto.exe`. That build needs the .NET 10 Desktop Runtime.

To publish a self-contained folder that does not need a separate runtime install:

```
dotnet publish -c Release -r win-x64 --self-contained true -o publish
```

Run `publish\Sotto.exe`.

## Run

```
dotnet run -c Release
```

On launch the overlay slides down at the top of the selected display and stays paused. Use the tray icon for Play, Reset, speed, Show/Hide, and Settings. The Settings footer also has Play, Reset, Hide, and speed.

Hover the overlay to pause and to show the control bar. The mouse wheel nudges the script whenever the pointer is over the overlay. An explicit pause stays paused after the pointer leaves.

Settings holds a library of named scripts, with search, import of text, Markdown, and Word files, and export of plain text. A line that starts with `#` or a line that is only `---` marks a section. Jump to a section from Settings, the overlay, or the next and previous section shortcuts, then continue from there.

The overlay can stay at the top of the screen or float. A floating overlay can be dragged and resized. Play can start with a countdown. Appearance includes a few text colors. Voice can pick a microphone. If that input stays quiet, the overlay names it. If the chosen input disappears, Sotto reconnects or falls back to the default microphone.

Global shortcuts are off until you enable them. Defaults are Ctrl+Shift+P/H, Ctrl+Shift+Arrow keys, and Ctrl+Shift+PageDown/PageUp for sections. Each shortcut can be changed in Settings.

Hide from screen recordings is on by default. Settings shows whether Windows applied the exclusion. Hardware capture, cameras, Remote Desktop, and some Zoom or driver modes can still see the windows. Test before a live call.

Settings are stored in `%LOCALAPPDATA%\Sotto\settings.json`. An existing `%LOCALAPPDATA%\NotchPrompter\settings.json` is copied on first launch.

## Notes

This is a clean-room Windows rewrite. Overlay sizes are device-independent pixels. The overlay sits flush with the top of the chosen monitor.
