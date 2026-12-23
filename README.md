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

Sotto sits discreetly at the top edge of your screen — or floats wherever you place it — so you can read scripts while maintaining natural eye contact with your camera. It stays out of screen recordings by default, scrolls smoothly with your voice or at a steady pace, and keeps every setting local on your machine.

<p align="center">
  <img src="Assets/screenshots/sotto-dark.png" alt="Sotto Dark mode — docked overlay and script editor" width="760" />
</p>

<p align="center">
  <img src="Assets/screenshots/sotto-light.png" alt="Sotto Light mode — overlay and appearance settings" width="760" />
</p>

## Download

1. Download the self-contained 64-bit **`Sotto.exe`** from the [GitHub Releases](https://github.com/dimension-drifter/sotto/releases) page.
2. Run `Sotto.exe` directly — no installer and no separate .NET runtime required.
3. Click the **Sotto** icon in the Windows system tray (or hover over the overlay) to open Settings, start playback, or adjust speed.

> **Note:** Windows SmartScreen may display an unknown publisher prompt because the executable is unsigned.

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

- [x] **Docked or floating overlay** — Dock to the top-left, center, or right of any monitor, or switch to floating mode to drag and resize freely.
- [x] **Voice-activated scrolling** — Uses Windows WASAPI shared-mode audio capture to scroll smoothly while you speak, ease to a stop when you pause, and show a subtle speaking cue on the overlay.
- [x] **Smart paste (Markdown & JSON)** — Paste Markdown or JSON directly into the script editor to turn headings into `#` section markers and extract readable script text automatically. Plain text paste stays untouched.
- [x] **Script library & sections** — Manage multiple scripts, search across titles and bodies, jump between `#` and `---` sections from Settings or the overlay popover, and import `.txt`, `.md`, or `.docx` files.
- [x] **Minimal typography & themes** — Obsidian Dark and Archival Light themes, four typefaces (Sans, Serif, Rounded, Mono), custom text colors, and smooth eased top/bottom edge fades.
- [x] **Hover controls & countdown** — Pause on hover, nudge with the scroll wheel, step back a few lines, and optionally run a short countdown before scrolling begins.
- [x] **Instant global shortcuts** — Optional customizable system-wide hotkeys for Play/Pause, Show/Hide, Speed Up/Down, Scroll Up/Down, and Next/Previous Section.
- [x] **Screen-capture exclusion** — Hidden from Windows screen recordings and screenshots by default via `SetWindowDisplayAffinity`.

## Microphone Permission

Voice activation reads input levels locally via Windows WASAPI shared-mode capture. If Windows blocks microphone access or the level meter stays at `0%`:

1. Open **Windows Settings → Privacy & security → Microphone**.
2. Enable **Microphone access** and **Let desktop apps access your microphone**.
3. Confirm an active input device is enabled in **Settings → System → Sound** and is not locked in exclusive mode by another application.

## Privacy

- **100% local** — Sotto makes no network requests, collects no telemetry, and sends no audio or script data anywhere.
- **Local storage** — Scripts and preferences are stored only in `%LOCALAPPDATA%\Sotto\settings.json`.
- **Capture hiding** — Enabled by default so the overlay, Settings window, and dialogs stay out of screen shares and recordings (a physical camera pointed at your display can still see the screen).

## Credits

Sotto was inspired by [NotchPrompter](https://github.com/jpomykala/NotchPrompter).

## License

Free for personal, non-commercial use. Commercial use is prohibited without prior written permission. See [LICENSE](LICENSE) for full terms.
