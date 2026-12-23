# Sotto preservation contract

This file lists the features, commands, bindings, setting keys, shortcuts, and Win32 calls that a visual redesign must keep. Voice capture, tray, hotkeys, script storage, and `SetWindowDisplayAffinity` capture hiding stay intact.

## App lifecycle

- Single instance mutex `Sotto.SingleInstance`. A second launch shuts down.
- `ShutdownMode=OnExplicitShutdown`. Exit is from the tray menu.
- Settings persist to `%LOCALAPPDATA%\Sotto\settings.json` through `SettingsStore`. Writes go to a `.tmp` file, then copy, then delete the temp file.
- Saves debounce 300 ms after layout or setting changes. Exit writes immediately.
- `PrompterEngine` owns playback, offset, hover freeze, countdown, and voice scroll math. Do not change voice scroll math.

## Script library and storage

Setting keys on `AppSettings` and `settings.json` (camelCase):

- `scripts` (`id`, `name`, `body`), `activeScriptId`, legacy `script`
- `speed`, `fontSize`, `lineSpacing`, `pauseOnHover`
- `width`, `height`, `voiceActivation`, `audioThreshold`
- `fontDesign` (`default`, `serif`, `rounded`, `monospaced`)
- `selectedScreenIndex`, `selectedScreenId`
- `enableTopFade`, `enableBottomFade`, `topFadeHeight`, `bottomFadeHeight`
- `showHoverControls`, `hideFromScreenRecording`
- `theme` (`dark`, `light`)
- `horizontalAlignment` (`left`, `center`, `right`)
- `textAlignment` (`leading`, `center`, `trailing`)
- `showProgressBar`, `enableGlobalKeyboardShortcuts`
- `speedIncrement`, `manualScrollAmount`
- `placementMode` (`docked`, `floating`), `floatLeft`, `floatTop`
- `textColor` (`theme`, `white`, `black`, `green`, `cyan`, `yellow`, `magenta`)
- `countdownSeconds`, `microphoneId`, `showSpeakingGlow`
- `shortcuts.play|hide|slower|faster|up|down|nextSection|previousSection` with `control`, `shift`, `alt`, `win`, `key`

Commands:

- New script, rename, delete (keep at least one), search titles and bodies, select script
- Import `.txt`, `.md`, `.markdown`, `.docx`, `.rtf`, `.html`, `.htm`, `.pdf`
- Export `.md` or `.txt`
- Drop supported files onto Settings
- Paste Markdown or JSON through `ScriptPasteFormatter`
- Context menu: insert divider `---`, insert heading `# Heading`
- Cue jump from Settings cue list and overlay cue picker
- Headings `#` `##` `###` and `---` split cues. `[pause]` and other bracket cues stay visible and do not trigger actions.

## Settings window commands and bindings

Named controls that code-behind reads:

- Tabs: `TabScript`, `TabAppearance`, `TabLayout`, `TabBehavior`, `TabVoice`, `TabShortcuts`
- Script: `ScriptSearch`, `ScriptList`, `ScriptEditor`, `NewScriptButton`, `CompactNewScriptButton`, `WordCountLabel`, `CueCard`, `SectionJumpList`, `CueCountLabel`, `PasteBadge`
- Appearance: `FontDefault`, `FontSerif`, `FontRounded`, `FontMono`, `FontSizeSlider`, `LineSpacingSlider`, `AlignLeft`, `AlignCenter`, `AlignRight`, `ColorTheme`, `ColorWhite`, `ColorBlack`, `ColorGreen`, `ColorCyan`, `ColorYellow`, `ColorMagenta`, `ThemeDark`, `ThemeLight`, `TopFadeCheck`, `BottomFadeCheck`, `TopFadeSlider`, `BottomFadeSlider`
- Layout: `WidthSlider`, `HeightSlider`, `FloatCheck`, `PosLeft`, `PosCenter`, `PosRight`, `ScreenBox`
- Behavior: `SpeedSlider`, `CountdownCheck`, `CountdownSlider`, `HoverPauseCheck`, `HoverControlsCheck`, `ProgressCheck`, `CaptureCheck`, `CaptureStatusLabel`
- Voice: `VoiceCheck`, `MicBox`, `GlowCheck`, `ThresholdSlider`, `LevelBar`, `LevelLabel`, `MeterHost`, `ThresholdMarker`, `MicStatusText`
- Shortcuts: `ShortcutsCheck`, `ShortcutPlayBtn`, `ShortcutHideBtn`, `ShortcutSlowerBtn`, `ShortcutFasterBtn`, `ShortcutUpBtn`, `ShortcutDownBtn`, `ShortcutNextBtn`, `ShortcutPreviousBtn` and matching `*Label` blocks, `ShortcutCaptureHint`, `HotkeyStatus`, `IncrementSlider`, `ScrollAmountSlider`
- Transport: `PlayButton`, `PlayLabel`, `PlayFooterGlyph`, `ShowHideButton`, `ShowHideLabel`, `FooterSpeedLabel`, `DoneButton`
- Chrome: `CloseButton`, `VersionLabel`, `MakerLabel`, `ModalScrim`

Local Settings keys:

- `Ctrl+F` focuses script search
- `Escape` closes Settings, or cancels shortcut capture
- Shortcut capture requires a modifier plus a supported key. Duplicate chords are rejected.

Footer credit `Made by Deepam Tater` opens `https://github.com/dimension-drifter`.

## Overlay commands

- Hover pauses scroll when `pauseOnHover` is on and voice is off
- Wheel nudges by `notches * 10 * 2`
- Hover bar: play/pause, scroll back 20 pt, cue picker, stop and open Settings, open Settings
- Floating mode: drag to move, drag a 14 px edge or corner to resize. Width clamps 150 to 600. Height clamps 80 to 500.
- Docked mode: top of the chosen display, left/center/right with 20 px pad
- Multi-monitor: `SelectedScreenId` then `SelectedScreenIndex`, `EnumDisplayMonitors`, `GetMonitorInfo`, `ClampFloating`
- Show/hide slides the overlay off the top unless animation is off or the hotkey requested no animation
- Countdown pill, progress bar, eyeline tick, speaking tally rule, silence hint, voice cue
- `TextOptions.TextFormattingMode=Ideal` on the overlay

## Tray

`NotifyIcon` with left click opening Settings. Context menu:

- Hide Sotto / Show Sotto
- Play / Pause / Play, voice active (disabled while voice is on)
- Reset to start (confirm dialog)
- Speed up, Speed down
- Settings
- Exit

Tray icon follows `SystemUsesLightTheme`. Menu is restyled for light and dark. Capture hiding applies to the menu handle when it opens.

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

Hotkeys stay instant. They do not use spring animation.

## Voice

- WASAPI shared-mode capture on a background MTA thread `Sotto.Mic`
- Device pick: saved `microphoneId`, then default console, communications, multimedia, then first active capture endpoint
- `AudioDeviceWatch` refreshes the mic list and recovers capture
- Failures surface as `CaptureFailure` and a Settings alert
- Threshold, hangover 0.35 s, ramp up tau 0.10, ramp down tau 0.16
- Silence hint after 4 s of quiet, or immediately when no microphone is available
- Speaking glow is optional

## Win32 and capture hiding

Overlay init order in `OnSourceInitialized` must stay:

1. `WindowInteropHelper.Handle`
2. `HwndSource.FromHwnd`
3. `AddHook(WndProc)`
4. `Win32.ApplyOverlayStyles`
5. `ApplyCaptureAffinity`

`ApplyOverlayStyles` sets `WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST`, `DWMWA_WINDOW_CORNER_PREFERENCE=DONOTROUND`, `DWMWA_NCRENDERING_POLICY=DISABLED`.

`WndProc` handles `WM_MOUSEACTIVATE` with `MA_NOACTIVATE`, and `WM_DISPLAYCHANGE` / `WM_DPICHANGED` by replacing the overlay and cycling capture affinity.

Never set `AllowsTransparency=True` on the overlay. Layered windows make `SetWindowDisplayAffinity` fail with error 8.

Capture hiding:

- `SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE=0x11)` when hide is on, else `WDA_NONE`
- `GetWindowDisplayAffinity` verifies the result
- Cycle `WDA_NONE` then reapply after DWM restart, display change, or DPI change
- Applied to overlay, Settings, confirm dialogs, and the tray menu
- A 3 s timer watches the `dwm` process id

Other Win32:

- `GetWindowLong` / `SetWindowLong` / `SetWindowPos`
- `SetWindowRgn` with `CreateRoundRectRgn`, `CreateRectRgn`, `CombineRgn` for docked and floating shapes
- `GetCursorPos`, `GetDpiForWindow`, `GetWindowRect`, `MonitorFromWindow`
- `DwmSetWindowAttribute` for corner preference. Settings also uses `DWMWA_USE_IMMERSIVE_DARK_MODE=20`
- `RegisterHotKey` / `UnregisterHotKey`
- `DestroyIcon` is declared and unused by current UI

## Dialogs

`ConfirmWindow.Ask` and `AskName` cover reset, delete, rename, import failure, keep-one-script, and microphone errors. Dialogs inherit capture hiding from Settings or the tray caller.

## Out of scope for deletion

Do not remove tray, hotkeys, WASAPI capture, script files, settings store, overlay drag/resize, multi-monitor docking, or capture hiding while restyling Settings and the overlay.
