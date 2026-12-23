# Sotto interface system

Warm Pearl Stone studio and a smoked HUD. Pearl is the default. Studio.Dark is Smoked Carbon.

## Direction

Personality: quiet writing desk.
Foundation: pearl stone and white elevated surfaces.
Depth: hairline borders. Dock and popovers may use a soft ambient shadow. The canvas stays flat.

## Tokens

Spacing: 4, 8, 12, 16, 24.

Radius: inner 6, control 12, popover 16, dock 18. Outer radius equals inner radius plus padding.

Hairline: Studio.Hairline `#16171719`. Studio.HairlineStrong `#29171719`. HUD border `#1FFFFFFF`.

Studio.Paper `#F6F5F1`. Studio.Sidebar `#ECEAE3`. Studio.Elevated `#FFFFFF`. Studio.SubtleFill `#E5E2D9`. Studio.Ink `#171719`. Studio.Accent `#8C2736`. Studio.Accent hover `#741E2B`. Studio.Danger `#B91C1C`. HUD surface `#EB0C0C0E`. HUD live `#D9485B`. HUD warning `#E5A93C`.

Studio.Dark paper `#131315`. Sidebar `#0E0E10`. Elevated `#1C1C20`. Ink `#F3F2EE`. Accent `#C44558`.

Type:
- EB Garamond for the Sotto wordmark, script title, and popover titles.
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

Dock: white floating bar, radius 18, padding 6, hairline, soft shadow. Reset, Hide, speed, Style, Position, and Voice and More are borderless ghost controls. Groups split with 1 by 18 hairlines.

Popovers: white surface, radius 16, HairlineStrong, ambient shadow, EB Garamond title, close button, 16 to 20 padding. Voice and More groups MICROPHONE, PLAYBACK, PRIVACY, THEME, and SHORTCUTS.

Scrollbars are 5 px overlay thumbs. Idle opacity is low. Hover raises opacity. No default Aero2 or white scrollbars.

Keyboard focus uses the accent focus ring. Text fields suppress the dotted adorner.

## Ban list

- No 6-tab settings sidebar.
- No default Aero2 or white scrollbars.
- No nested bordered cards.
- No `#3B82F6` outlines, neon glows, or pure-white Done buttons on dark surfaces.
- No toast overlapping teleprompter text.
- No Wispr teal. No Tailwind blue.

## Decisions

- Overlay never sets `AllowsTransparency=True`. Capture hiding depends on a non-layered window.
- HUD morph changes window width, height, and corner radius.
- Tray and global hotkeys keep their existing Win32 paths.
- Voice scroll math is out of scope for visual work.
- Studio.Dark is Smoked Carbon. First paint is Warm Pearl Stone.
