# Sotto functional spec

This file lists every user-facing capability in Sotto 1.4.0 at commit `8691b8c6cf5a0f9ce2d27f6726c5d31abf7cf063`. A view-layer rebuild must keep each item. Layout of the old Settings window is omitted.

## App lifecycle

- One process. Mutex `Sotto.SingleInstance`. A second launch exits.
- `ShutdownMode=OnExplicitShutdown`. Exit is from the tray menu.
- Settings live in `%LOCALAPPDATA%\Sotto\settings.json`. Writes go to a `.tmp` file, then copy, then delete the temp file.
- Saves debounce 300 ms after a setting or layout change. Exit writes immediately.
- `PrompterEngine` owns playback, offset, hover freeze, countdown, and voice scroll math. Voice math stays unchanged.

## Script library

- Create a script. Default name is Untitled with an empty body.
- Search titles and bodies. `Ctrl+F` focuses search.
- Select a script. Selecting resets playback to the start of that script.
- Rename through a name dialog.
- Delete after confirm. The library keeps at least one script.
- Import `.txt`, `.text`, `.md`, `.markdown`, `.docx`, `.rtf`, `.html`, `.htm`, `.pdf`.
- Export `.md` or `.txt`.
- Drop supported files onto the studio window to import them.
- Paste Markdown or JSON. `ScriptPasteFormatter` turns headings into `#` markers and extracts readable text. Plain paste stays unchanged. A short badge reports the conversion.
- Editor context menu inserts `---` or `# Heading`.
- Word count and estimated read time at 140 words per minute. Bracket cues are excluded from the count.
- Headings `#`, `##`, `###` and a `---` line split cues. Cue jump from the studio list and from the overlay picker. Playback continues from that cue.
- `[pause]` and other bracket cues stay visible and do not trigger actions.

## Settings that persist

Keys on `AppSettings` and `settings.json` (camelCase):

- `scripts` (`id`, `name`, `body`), `activeScriptId`, legacy `script`
- `speed` (1 to 100, default 12), `fontSize` (8 to 80, default 12), `lineSpacing` (0 to 20, default 8)
- `pauseOnHover` (default true)
- `width` (150 to 600, default 184), `height` (80 to 500, default 150)
- `voiceActivation`, `audioThreshold` (0 to 0.1, default 0.01)
- `fontDesign`: `default`, `serif`, `rounded`, `monospaced`
- `selectedScreenIndex`, `selectedScreenId`
- `enableTopFade`, `enableBottomFade`, `topFadeHeight`, `bottomFadeHeight` (10 to 150, default 40)
- `showHoverControls`, `hideFromScreenRecording` (default true)
- `theme`: `dark`, `light`
- `horizontalAlignment`: `left`, `center`, `right`
- `textAlignment`: `leading`, `center`, `trailing`
- `showProgressBar`, `enableGlobalKeyboardShortcuts`
- `speedIncrement` (1 to 10, default 2), `manualScrollAmount` (10 to 100, default 50)
- `placementMode`: `docked`, `floating`. `floatLeft`, `floatTop`
- `textColor`: `theme`, `white`, `black`, `green`, `cyan`, `yellow`, `magenta`
- `countdownSeconds` (0 to 10, default 3). 0 means no countdown.
- `microphoneId`, `showSpeakingGlow`
- `shortcuts.play|hide|slower|faster|up|down|nextSection|previousSection` with `control`, `shift`, `alt`, `win`, `key`

Every setting above stays bound and persisted after the rebuild.

## Studio commands

- Play or pause. Space when focus is not in a text field.
- Reset to start, with confirm. R when focus is not in a text field.
- Show or hide the overlay. H when focus is not in a text field.
- Speed stepper using `speedIncrement`.
- Escape closes the studio, or cancels shortcut capture.
- Footer credit `Made by Deepam Tater` opens `https://github.com/dimension-drifter`.
- Version label shows the assembly version.

Appearance controls: typeface, size, line spacing, text alignment, text color, overlay theme, top fade on/off and height, bottom fade on/off and height. A live mini preview of the active script updates with those values.

Layout controls: width, height, floating on/off, dock left/center/right, display picker. A monitor diagram shows the overlay on the chosen display.

Behavior controls: scroll speed, countdown on/off and seconds, pause on hover, hover controls, progress bar, hide from screen recordings, capture status text.

Voice controls: voice activation, microphone picker, speaking tally, detection threshold, live level meter with threshold marker, microphone status, open Windows microphone privacy.

Shortcut controls: enable global shortcuts, capture a new chord for each of the eight actions, speed increment, scroll amount, registration status. Capture requires a modifier plus a supported key. Duplicate chords are rejected.

## Overlay

- Borderless, always on top, hidden from the taskbar, does not activate.
- Docked: top of the chosen display, left, center, or right, 20 px pad.
- Floating: drag to move. Drag a 14 px edge or corner to resize. Width 150 to 600. Height 80 to 500. Position clamps to a monitor work area.
- Multi-monitor: `SelectedScreenId`, then `SelectedScreenIndex`, `EnumDisplayMonitors`, `GetMonitorInfo`, `ClampFloating`.
- Show and hide slides the overlay off the top unless animation is off or a hotkey asked for no animation.
- Hover pauses scroll when `pauseOnHover` is on and voice is off.
- Wheel nudges by `notches * 10 * 2`.
- Hover bar: play or pause, scroll back 20 pt, cue picker, stop and open Settings, open Settings.
- Cue picker lists parsed sections. Clicking a row jumps. Clicking the Cues header closes the picker.
- Countdown pill, progress bar, left eye-line tick, speaking tally, silence or missing-microphone status.
- Script text uses the chosen typeface, size, line spacing, alignment, and color. Headings render as hierarchy. Bracket cues render quieter. Empty script shows a placeholder.
- Top and bottom edge fades follow the fade settings.
- `TextOptions.TextFormattingMode=Ideal` and `TextHintingMode=Animated` on the overlay script.
- The overlay is not click-through. Pointer hits the overlay so hover, wheel, drag, and resize work.

## Tray

`NotifyIcon`. Left click opens the studio. Context menu:

- Hide Sotto / Show Sotto
- Play / Pause / Play, voice active (disabled while voice is on)
- Reset to start (confirm dialog)
- Speed up, Speed down
- Settings
- Exit

Tray icon follows `SystemUsesLightTheme`. Menu follows the overlay theme. Capture hiding applies to the menu handle when it opens.

## Global hotkeys

`HotkeyHost` uses a hidden `HwndSource` named `SottoHotkeys` with `WS_EX_TOOLWINDOW`. `RegisterHotKey` / `UnregisterHotKey`. `WM_HOTKEY` dispatches:

| Id | Action | Default |
| --- | --- | --- |
| 1 | Play/pause | Ctrl+Shift+P |
| 2 | Show/hide | Ctrl+Shift+H |
| 3 | Slower | Ctrl+Shift+Left |
| 4 | Faster | Ctrl+Shift+Right |
| 5 | Scroll up | Ctrl+Shift+Up |
| 6 | Scroll down | Ctrl+Shift+Down |
| 7 | Next section | Ctrl+Shift+PageDown |
| 8 | Previous section | Ctrl+Shift+PageUp |

Hotkeys stay instant. They do not use spring animation. Show/hide from a hotkey does not animate.

## Voice

- WASAPI shared-mode capture on background MTA thread `Sotto.Mic`.
- Device pick: saved `microphoneId`, then default console, communications, multimedia, then first active capture endpoint.
- `AudioDeviceWatch` refreshes the mic list and recovers capture.
- Failures surface as `CaptureFailure` and a studio alert.
- Threshold, hangover 0.35 s, ramp up tau 0.10, ramp down tau 0.16.
- Silence hint after 4 s of quiet, or immediately when no microphone is available.
- Speaking tally is optional and stored as `showSpeakingGlow`.

## Win32 and capture hiding

Overlay init order in `OnSourceInitialized` stays:

1. `WindowInteropHelper.Handle`
2. `HwndSource.FromHwnd`
3. `AddHook(WndProc)`
4. `Win32.ApplyOverlayStyles`
5. `ApplyCaptureAffinity`

`ApplyOverlayStyles` sets `WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST`, `DWMWA_WINDOW_CORNER_PREFERENCE=DONOTROUND`, `DWMWA_NCRENDERING_POLICY=DISABLED`.

`WndProc` handles `WM_MOUSEACTIVATE` with `MA_NOACTIVATE`, and `WM_DISPLAYCHANGE` / `WM_DPICHANGED` by replacing placement and cycling capture affinity.

Never set `AllowsTransparency=True` on the overlay. Layered windows make `SetWindowDisplayAffinity` fail with error 8.

Capture hiding:

- `SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE=0x11)` when hide is on, else `WDA_NONE`
- `GetWindowDisplayAffinity` verifies the result
- Cycle `WDA_NONE` then reapply after DWM restart, display change, or DPI change
- Applied to overlay, studio, confirm dialogs, and the tray menu
- A 3 s timer watches the `dwm` process id

Other Win32:

- `GetWindowLong` / `SetWindowLong` / `SetWindowPos`
- `SetWindowRgn` with `CreateRoundRectRgn`, `CreateRectRgn`, `CombineRgn` for docked and floating shapes
- `GetCursorPos`, `GetDpiForWindow`, `GetWindowRect`, `MonitorFromWindow`
- `DwmSetWindowAttribute` for corner preference. The studio uses `DWMWA_WINDOW_CORNER_PREFERENCE=33` and immersive dark mode when the dark studio theme is on.
- `RegisterHotKey` / `UnregisterHotKey`

## Dialogs

`ConfirmWindow.Ask` and `AskName` cover reset, delete, rename, import failure, keep-one-script, and microphone errors. Dialogs inherit capture hiding from the studio or the tray caller.

## Out of scope for deletion

Tray, hotkeys, WASAPI capture, script files, settings store, overlay drag and resize, multi-monitor docking, and capture hiding stay while the view layer is replaced.
