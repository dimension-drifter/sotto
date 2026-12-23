# Sotto interface system

Warm Editorial Paper studio and a smoked HUD. Paper is the default. Studio.Dark is warm ink. Tokens match `internal/sotto-ui-rebuild/tokens.md`.

## Direction

Personality: Warmth and Approachability, held to a writing desk.
Foundation: warm paper and linen.
Depth: hairline borders. No nested cards. No drop shadows on the canvas.

## Tokens

Spacing: 4, 8, 12, 16, 24.

Radius: inner 6, control 8, popover 12, dock 16. Outer radius equals inner radius plus padding.

Hairline: Studio.Hairline `#141A1917`. HUD border `#1AFFFFFF`.

Studio.Paper `#FAF9F5`. Studio.Sidebar `#F2F0E8`. Studio.Elevated `#FFFFFF`. Studio.SubtleFill `#EAE7DD`. Studio.Ink `#1A1917`. Studio.Accent `#034F46`. Studio.Danger `#C83E2B`. HUD surface `#E60D0D0C`. HUD warning `#E5A93C`.

Type:
- EB Garamond for the Sotto wordmark and the script title.
- Figtree for studio chrome, labels, and controls.
- JetBrains Mono for tabular metadata, speed, word count, and shortcut keycaps.
- Overlay script still follows the saved `fontDesign` setting.

Packaged fonts live in `Assets/Fonts/` as Resource items. FontFamily uses `pack://application:,,,/` plus `./Assets/Fonts/#Family Name`.

## Height tiers

- Compact: 28. Icon buttons, rail row actions, HUD hover icons.
- Primary: 34. Play, dock actions, dialog confirm.
- Do not mix 30 or 32 into these tiers.

## Patterns

Buttons use 28 or 34 height, padding from the spacing scale, and press scale 0.97.

Popovers: Style 320 by 420, Position 300 by 360, Voice and More 340 by 480. Fill is linen. One hairline. No nested bordered cards.

Scrollbars are 5 px overlay thumbs. Idle opacity is low. Hover raises opacity. No default Aero2 or white scrollbars.

Keyboard focus uses a 2 px warm accent FocusVisualStyle. Text fields suppress the dotted adorner.

## Ban list

- No 6-tab settings sidebar.
- No default Aero2 or white scrollbars.
- No nested bordered cards.
- No `#3B82F6` outlines, neon glows, or pure-white Done buttons on dark surfaces.
- No toast overlapping teleprompter text.

## Decisions

- Overlay never sets `AllowsTransparency=True`. Capture hiding depends on a non-layered window.
- HUD morph stays inside the existing client area.
- Tray and global hotkeys keep their existing Win32 paths.
- Voice scroll math is out of scope for visual work.
- Studio.Dark is a warm-ink toggle. First paint is Warm Editorial Paper.
