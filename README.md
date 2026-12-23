# Sotto

A minimal teleprompter overlay for Windows.

## Download

Download the self-contained 64-bit `Sotto.exe` from the [Releases](https://github.com/dimension-drifter/sotto/releases) page and run it directly. No separate .NET runtime is required.

Windows SmartScreen may show an unknown publisher prompt because the binary is unsigned.

## Run from Source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows:

```powershell
dotnet run -c Release
```

To build a self-contained single-folder output:

```powershell
dotnet publish Sotto.csproj -c Release -r win-x64 --self-contained true -o publish
```

## Features

- **Docked or floating overlay** — sits cleanly at the top edge of any display or floats where you drag and resize it.
- **Voice-activated scrolling** — smoothly advances while the microphone hears speech, eases to a stop when you pause, and shows a subtle speaking cue on the overlay.
- **Script library** — manage multiple scripts, search, jump between `#` / `---` sections, and import `.txt`, `.md`, or `.docx` files.
- **Minimal typography** — Sans, Serif, Rounded, and Mono reading styles, light and dark themes, custom colors, and adjustable edge fades.
- **Global shortcuts & privacy** — optional customizable shortcuts and Windows screen-capture exclusion enabled by default.
- **Local settings** — stored in `%LOCALAPPDATA%\Sotto\settings.json`.

## Microphone Permission

Voice activation uses Windows WASAPI shared-mode audio capture. If Windows blocks microphone access:

1. Open **Settings → Privacy & security → Microphone**.
2. Turn on **Microphone access** and **Let desktop apps access your microphone**.
3. Confirm an active input device is enabled in **Settings → System → Sound** and is not locked in exclusive mode by another app.

## Credits

Sotto was inspired by [NotchPrompter](https://github.com/jpomykala/NotchPrompter).

## License

Free for personal, non-commercial use. Commercial use is prohibited without prior written permission. See [LICENSE](LICENSE) for details.
