<p align="center">
  <img src="Assets/sotto-logo.svg" width="76" height="76" alt="Sotto logo" />
</p>

<h1 align="center">Sotto</h1>

<p align="center">
  A quiet, minimal teleprompter overlay for Windows.
</p>

<p align="center">
  <a href="https://github.com/dimension-drifter/sotto/releases/latest">Download Latest Release</a>
  &nbsp;·&nbsp;
  <a href="#features">Features</a>
  &nbsp;·&nbsp;
  <a href="#run-from-source">Run from Source</a>
  &nbsp;·&nbsp;
  <a href="#microphone-permission">Microphone</a>
  &nbsp;·&nbsp;
  <a href="#privacy">Privacy</a>
</p>

---

Sotto is a writing studio and a teleprompter HUD for Windows. The studio uses a warm pearl canvas and an oxblood accent. You edit the script there, then start playback from the floating dock. The HUD sits at the top edge of the screen, or floats where you place it, so you can read while you look toward the camera. It stays out of screen recordings by default, scrolls with your voice or at a steady pace, and keeps every setting on your machine.

<p align="center">
  <img src="Assets/screenshots/sotto-light.png" alt="Sotto writing studio with the warm pearl canvas, script rail, and floating dock" width="760" />
</p>

<p align="center">
  <img src="Assets/screenshots/sotto-dark.png" alt="Sotto live reading HUD with the current line and the level meter" width="760" />
</p>

## Download

1. Download the self-contained 64-bit **`Sotto.exe`** from the [GitHub Releases](https://github.com/dimension-drifter/sotto/releases) page.
2. Run `Sotto.exe`. No installer and no separate .NET runtime are required.
3. Click the **Sotto** icon in the Windows system tray, or hover over the overlay, to open Settings, start playback, or change speed.

> **Note:** Windows SmartScreen may show an unknown publisher prompt because the executable is unsigned.

## Run from Source

Requires Windows 10/11 and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/dimension-drifter/sotto.git
cd sotto
dotnet run -c Release
```

To build a self-contained single-file `win-x64` executable:

```powershell
dotnet publish Sotto.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish
```

## Features

- [x] **Writing studio.** Warm pearl canvas, collapsible script rail, and a floating dock with Play, Reset, Hide, speed, Style, Position, and Voice & More.
- [x] **Style, Position, and Voice & More.** Style sets the typeface, size, line spacing, alignment, text color, Warm Pearl or Smoked Carbon theme, and edge fades. Position sets dock or float, size, and monitor. Voice & More holds the microphone, playback, privacy, theme, and shortcut settings.
- [x] **Teleprompter HUD.** The armed pill shows a dot, Sotto, and a play glyph. Live reading uses a smoked HUD with the current line and a five-bar level meter. Hover opens Play, Reset, speed, stop, and Settings in a lip below the script.
- [x] **Docked or floating overlay.** Dock to the top-left, center, or right of any monitor, or switch to floating mode to drag and resize freely.
- [x] **Voice-activated scrolling.** Uses Windows WASAPI shared-mode audio capture to scroll while you speak and ease to a stop when you pause. The level meter moves while the microphone hears speech.
- [x] **Cue picker.** Split a script with `#` headings or `---` dividers, then jump to a cue from the studio list or the overlay. Playback continues from that cue.
- [x] **Smart paste (Markdown and JSON).** Paste Markdown or JSON into the script editor to turn headings into `#` section markers and extract readable script text. Plain text paste stays unchanged.
- [x] **Script library.** Manage multiple scripts, search titles and bodies, drop a file onto the studio to import it, and import or export `.txt`, `.md`, `.docx`, `.rtf`, `.html`, or `.pdf` files.
- [x] **Typography and themes.** Warm Pearl and Smoked Carbon themes, four typefaces (Sans, Serif, Rounded, Mono), custom text colors, and eased top and bottom edge fades.
- [x] **Hover controls and countdown.** Pause on hover, nudge with the scroll wheel, step back a few lines, stop back to the studio, and optionally run a short countdown before scrolling begins.
- [x] **Instant global shortcuts.** Optional customizable system-wide hotkeys for Play/Pause, Show/Hide, Speed Up/Down, Scroll Up/Down, and Next/Previous Section.
- [x] **Screen-capture exclusion.** Hidden from Windows screen recordings and screenshots by default via `SetWindowDisplayAffinity`. Turn **Hide from screen recordings** off in Voice & More if you want the studio and HUD to appear in a capture.

## Microphone Permission

Voice activation reads input levels locally via Windows WASAPI shared-mode capture. If Windows blocks microphone access or the level meter stays at `0%`:

1. Open **Windows Settings → Privacy & security → Microphone**.
2. Enable **Microphone access** and **Let desktop apps access your microphone**.
3. Confirm an active input device is enabled in **Settings → System → Sound** and is not locked in exclusive mode by another application.

## Privacy

- **Local only.** Sotto makes no network requests, collects no telemetry, and sends no audio or script data anywhere.
- **Local storage.** Scripts and preferences stay in `%LOCALAPPDATA%\Sotto\settings.json`.
- **Capture hiding.** Enabled by default so the overlay, Settings window, and dialogs stay out of screen shares and recordings. A physical camera pointed at the display can still see the screen.

## Credits

Sotto was inspired by [NotchPrompter](https://github.com/jpomykala/NotchPrompter).

Made by [Deepam Tater](https://github.com/dimension-drifter).

## License

Free for personal, non-commercial use. Commercial use is prohibited without prior written permission. See [LICENSE](LICENSE) for full terms.
