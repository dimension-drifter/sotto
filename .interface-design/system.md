# Sotto interface system

Warm graphite studio chrome for Settings, overlay, and dialogs. Palette stays `#111110` / `#161614` / `#E04F33`.

## Direction

Dense desktop tool. Hairline borders, matte surfaces, one tally accent. No default Windows popups.

## Tokens

Spacing: 4, 8, 12, 16.

Radius: inner 6, outer 10. Popup outer 8 with 4 padding and 4 item radius.

Surfaces, low to high: Base `#111110`, Canvas `#161614`, Card `#1C1C1A`, Control `#262623`, Track `#121210`.

Borders: hairline `#14FFFFFF`, strong `#24FFFFFF`, specular top `#1CFFFFFF` fading out.

Type: Segoe UI Variable Text. Display titles use Segoe UI Variable Display. Numerals are tabular.

## Height tiers

- Icon: 28. Ghost icon buttons, color swatches, footer stepper glyphs, overlay hover icons.
- Control: 32. Search, ComboBox, tactile buttons, keycaps, caption close, new-script button, dialog buttons, dialog input, footer speed track.
- Nav: 34. Sidebar tab rows.

Do not mix 30 into these tiers.

## Patterns

Settings tabs share the same page padding 18,16, section hairline, and 32 control height.

ComboBox dropdown, ContextMenu, ToolTip, and ConfirmWindow use Card fill, 1px hairline, and a specular top edge.

Scrollbars are 5px overlay thumbs. Idle opacity is 0. Hover raises opacity to 1.

Keyboard focus uses a 2px tally FocusVisualStyle. Text fields and the script editor suppress the dotted adorner and use a tally border or caret instead.

Press scale is 0.97. Frequent actions, including tab switches and ComboBox open, run at 0ms. Other UI motion stays at or under 200ms. Hotkeys stay instant.

## Decisions

- Overlay never sets `AllowsTransparency=True`. Capture hiding depends on a non-layered window.
- Tray and global hotkeys keep their existing Win32 paths.
- Confirm dialogs stay non-layered so `SetWindowDisplayAffinity` can apply.
- Voice scroll math is out of scope for visual work.
- Overlay reading uses the full window height, with a few pixels under the last line so the letters stay whole. Hover controls open in a row below the reading area and collapse when the pointer leaves.
- Cue picker opens below the reading area so the script stays visible. Hover controls hide while cues are open.
- Speaking motion is a 3 px tally rule above the first script line. It opens from the center while the microphone hears speech.
