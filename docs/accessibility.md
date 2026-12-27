# Accessibility audit — Mouse Manager Pro (Bench redesign)

Scope: the custom-painted WinForms UI after the Bench redesign: `Theme.cs`, `Controls.cs`, `MainForm.cs`, `Pages/*.cs`, `Dialogs.cs` and `TrayService.cs` as they are on the design branches. Checked by reading the code and by computing WCAG contrast from the colour tokens. Not checked: a real screen reader (Narrator / NVDA), high-contrast Windows themes, 200 % display scaling, and live tab traversal — see "Not verified".

## Contrast (WCAG 2.1, AA: 4.5:1 for normal text, 3:1 for large or bold text and UI edges)

Computed from the tokens in `src/MouseMaster.App/Theme.cs`.

| Pair | Dark | Light | AA normal text |
| --- | --- | --- | --- |
| text on bg | 15.47 | 15.70 | pass |
| text on surface | 14.63 | 17.77 | pass |
| text on surface2 | 13.26 | 16.56 | pass |
| muted on bg | 6.92 | 5.76 | pass |
| muted on surface | 6.55 | 6.52 | pass |
| muted on surface2 | 5.93 | 6.08 | pass |
| primary on bg | 8.66 | 5.05 | pass |
| primary on surface | 8.19 | 5.71 | pass |
| primary on surface2 | 7.42 | 5.33 | pass |
| onPrimary on primary (buttons, selected segment) | 8.63 | 5.71 | pass |
| ok on surface | 8.13 | 5.05 | pass |
| ok on surface2 | 7.37 | 4.70 | pass |
| danger on surface | 6.45 | 6.57 | pass |
| danger on surface2 | 5.84 | 6.13 | pass |

Focus ring: 2 px `primary` against the control fill and the page. The weakest case is primary on surface2 in light theme (5.33) and on a primary-filled control, where the ring sits on the page: 5.05 on bg. Both pass the 3:1 UI-component rule.

Notes:
- `ok` on surface2 in light theme (4.70) is the tightest text pair. Do not darken `surface2` further.
- Disabled text is drawn at 90/255 alpha. WCAG exempts disabled controls from contrast rules; it is a deliberate choice.
- Nothing uses gradient text, glow or low-contrast placeholder grey.

## Keyboard

What works in the shared controls:

- `MMButton`, `IconButton`, `NavButton`, `ToggleSwitch`: `TabStop = true`, activation with Enter and Space, `NotifyDefault` not needed. Focus ring via `Ui.FocusRing` on `Focused`.
- `SegmentedControl`: Left and Right arrow keys move the selection; focus ring on the whole control.
- `MMTextBox`: the inner TextBox takes the caret; the outer field shows an amber border and ring while focused.
- `MainForm`: `Ctrl+1` to `Ctrl+5` switch pages from anywhere; the hint is shown in the title strip and each nav item shows its number.
- `ThemedDialog`: Esc cancels, Enter accepts when focus is not in a text field or on a button, and the heading is set as `AccessibleName`.
- `MappingPage`: `Ctrl+Enter` applies the draft.

Gaps by impact:

1. **Mouse-only lists (high).** The button list on the Buttons page and the profile list on the Profiles page are painted by the page; selection is handled in `OnMouseDown` on the page itself. They are not controls: `TabStop` is off, there is no focus ring, no arrow-key movement and no `AccessibleRole`. A keyboard-only user cannot change the selected button or profile. Fix: make the list a focusable control (or a real list control) with Up/Down/Home/End, Enter to pick, `AccessibleRole.List` + `AccessibleRole.ListItem`, and a 2 px amber focus outline on the selected row.
2. **Icon-only buttons have no name (high).** `IconButton` sets `AccessibleRole.PushButton` but no `AccessibleName`. The title-strip minimize, maximize and close buttons and the `+`/`-` repeat buttons in `MappingPage` are read as "button". Fix: add an `AccessibleName` property defaulting from `Icon`, and set `L.T` labels for window buttons.
3. **Text fields have no name (high).** `MMTextBox` wraps a borderless `TextBox` with no label link. The master hotkey field and the dialogs' text inputs are read without a name. Fix: put `AccessibleName` on the inner TextBox, pass the visible label text.
4. **Toggle state is not exposed (medium).** `ToggleSwitch` has `AccessibleRole.CheckButton` and now has a name on most instances (Settings page, Profiles page, sidebar, but check any toggle created without `AccessibleName`). It does not expose checked state to screen readers. Fix: override `CreateAccessibilityInstance` and return an object whose `State` includes `AccessibleStates.Checked` when `Checked`.
5. **Segment option is not exposed (medium).** `SegmentedControl` has `AccessibleRole.Grouping` but no name, and the selected option is only painted. Fix: set `AccessibleName` from the label above it and expose the selected option text in the value (`AccessibleObject.Value`).
6. **Tab order does not follow the visual order (low).** Controls are added in creation order. In `MainForm` the sidebar nav buttons come first, then the title-strip window buttons, then the page. That puts window buttons between the nav and the page content. Fix: set explicit `TabIndex` values per container (nav 0..4, page 0, title strip last).
7. **Focus after page switch (low).** `Navigate` does not move focus. After `Ctrl+1..5` or a mouse click on a nav item, focus stays on the clicked `NavButton` (good for Ctrl keys, confusing after a click on a list row that disappears). Fix: on `Ctrl+1..5` keep focus on the nav button and announce the page via `AccessibleName` on the page (already set from the class name — replace with the localized page title).
8. **Tray menu and balloons (low).** The tray uses the stock `ContextMenuStrip` with palette colours; items have text so they are named. The double-click action and the balloon tip text are plain and readable. Check the German strings for length in the balloon.

## Screen reader labels present

| Item | Role | Name |
| --- | --- | --- |
| `MMButton` | PushButton | from `Text` (auto) |
| `IconButton` | PushButton | none — gap |
| `NavButton` | PageTab | from `Text` (auto) |
| `ToggleSwitch` | CheckButton | from `Text` when set (sidebar, Settings, Profiles) |
| `SegmentedControl` | Grouping | none — gap |
| `MMTextBox` inner box | Edit | none — gap |
| `PageBase` | pane | class name without "Page" (English only) |
| `ThemedDialog` | dialog | heading text |
| Tray menu items | MenuItem | item text |

## Choices that already help

- Focus rings are always visible on keyboard focus for every `ThemedControl`; they are not removed by mouse use.
- Colour is never the only signal: active is a dot plus the word "Active", selected nav has a bar plus a lighter row and bold text, errors have an icon and text.
- Keycaps (`Ui.KeyCap`) show shortcuts next to the action, so shortcuts are discoverable without a manual.
- Empty states and errors are plain sentences that say what happened and what to do (e.g. hook failure dialog, empty event log on the Test page).
- Icons are 16 px vectors with round caps drawn at 1.6 px, which stay legible at 100 % and 125 % scaling.

## Not verified

- Real screen reader output (Narrator, NVDA): custom-painted controls need a live check after gaps 2–5 are fixed.
- Windows High Contrast themes: the palette is fixed, so high contrast mode will not override it. Acceptable for a personal tool; note it in known limits.
- 200 % scaling and small laptop screens (1366 x 768): the window minimum is 1080 x 700, which fits 1366 x 768 at 100 % only.
- Keyboard traversal of dialogs (ComboCaptureDialog, MacroRecordDialog) while recording, because they capture keys on purpose.

## Fix order

1. Keyboard access and names for the two painted lists (gap 1).
2. `AccessibleName` for `IconButton` and `MMTextBox` (gaps 2, 3).
3. Checked state on `ToggleSwitch` and value on `SegmentedControl` (gaps 4, 5).
4. Explicit tab order and localized page names (gaps 6, 7).
