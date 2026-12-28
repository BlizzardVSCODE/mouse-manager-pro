# Mouse Manager Pro 2.0 design

Mouse Manager Pro uses WinUI 3 (Windows App SDK 1.7) and the Windows 11 Fluent controls. The look is a dark or light Mica window with one muted sage green accent, like a small system utility.

Stack: .NET 8, WinUI 3 (`Microsoft.WindowsAppSDK` 1.7), unpackaged, self-contained single file. UI code lives in `src/MouseMaster.App`: `MainWindow.xaml(.cs)`, `FluentUi.cs`, `ButtonsPage.cs`, `ProfilesPage.cs`, `TestPage.cs`, `SettingsPage.cs`, `AboutPage.cs`, `Dialogs.cs` (ContentDialogs and the "/" action palette), `TrayService.cs`, `AppController.cs`. The engine in `src/MouseMaster.Core` has no UI.

## Window and material

- **Mica**: `Window.SystemBackdrop = new MicaBackdrop()` (Windows App SDK), with `DesktopAcrylicBackdrop` as the fallback. Page surfaces are transparent, so the real Mica material shows through; cards sit on top as translucent surfaces.
- **Title bar**: `ExtendsContentIntoTitleBar = true` with `SetTitleBar` on a 48 px strip: app icon (16 px) and "Mouse Manager Pro" on the left, the standard Windows 11 caption buttons on the right. Caption button colours follow light/dark and inactive states, with transparent backgrounds. Rounded corners come from Windows (DWM) for the unpackaged window.
- **Size**: default 1340 x 860, minimum 900 x 620 DIP. The minimum is scaled by the monitor scale.

## Navigation

`NavigationView` left pane with an app title in the title bar and five pages with Segoe Fluent Icons:

| Page | Glyph | Key |
| --- | --- | --- |
| Buttons | E962 | Ctrl+1 |
| Profiles | E8F1 | Ctrl+2 |
| Test | E9D9 | Ctrl+3 |
| Settings | E713 | Ctrl+4 |
| About | E946 | Ctrl+5 |

- Alt+Left / Alt+Right move to the previous / next page.
- The last page is saved in `%APPDATA%\Mouse Manager Pro\ui-state.txt` and restored on start.
- `PaneDisplayMode="Auto"`: the pane collapses to the icon rail on narrow windows; the status footer hides when the pane is collapsed.
- Pane footer: status dot and word (Active / Paused / Off), master hotkey in mono caps, active profile name, Enabled switch, Pause / Resume button.
- The Pause button follows the Pause state only. When Enabled is off, the Pause button is disabled, so the two controls cannot disagree.
- Focus moves to the page after navigation, so the pane toggle has no heavy focus box at rest.

## Theme and colour

- Follows the Windows light/dark setting by default; Settings offers System / Light / Dark.
- One accent for the whole app: a muted sage green (`#9DBE9B`) with dark text on top. There are no extra brand colours or gradients.
- Surfaces (`FluentUi.cs`): translucent card fill and 1 px card stroke, subtle fills for hover, dividers, secondary text, and quiet success / caution / critical status colours taken from the Fluent palette. Light cards are 90 % white with a stronger edge, so they separate clearly from light Mica.
- Typography: Segoe UI Variable (Text / Display via WinUI defaults), 26 page title, 22 brand, 18 editor title, 14 body, 13 controls, 12 captions, 11 chip hints. Keys, shortcuts and paths use Cascadia Mono with Consolas fallback.
- Keys are shown as Fluent keycap chips (`Ui.KeyCaps`, `Ui.KeyCapElement`): `Ctrl` `Alt` `M` in the pane, `Ctrl+K` on the action field, `Ctrl+Enter` under Apply.
- Spacing follows an 8 px grid: 32 px page side padding, 16 px card gaps, 16 px main card padding, 12 px inner panel padding, 8 px row gaps. Main cards use radius 6, inner panels and rows radius 4, keycaps radius 3. Controls use the Fluent defaults.
- Page headers show a title only. There are no filler subtitles.
- Icons: Segoe Fluent Icons only (`FontIcon`). No emoji.

## Pages

- **Buttons.** Left card: grouped list (Side buttons, Scroll and tilt, Extra buttons) of every mouse button with a mono id badge, name and action summary; selected row shows the accent bar. Right card: button name and ID, action kind `ComboBox` (Shortcut / Sequence / Macro / Disable), action field that opens the palette (shows keycaps or summary plus the Ctrl+K hint), Record shortcut button, Hold / Tap `ComboBox`, hint line. For Sequence / Macro: step list with edit, move up, move down, delete, Add key, Add delay, Record keys, repeat `NumberBox`. Footer is anchored to the bottom of the card: Reset on the left, accent Apply on the right, `Ctrl+Enter` hint below. A profile `ComboBox` in the page header picks the profile to edit.
- **Action palette** (Ctrl+K, `/` or the action field): `ContentDialog` with a search `TextBox`, grouped results (Recent, Common, Media and volume, Browser, Keys and control, Programs and system), a per-group icon, name and description, keycap hint, accent selection bar, Up/Down/Enter/Esc keys, and prompts for Type text, Open program, Open folder and Open URL. All catalog actions are included, plus a custom entry for any typed combo.
- **Profiles.** Left card: New profile (accent), Rename, Duplicate, Delete, the profile list, and Import JSON / Export all at the bottom of the card. Rows show a Default badge on the default profile and an In use now badge on the active profile. Right card: profile name, a plain state line (Default profile, in use / In use: app is in front / Picked by hand / Not in use), override banner with Back to auto, Use as default and Export, a Mappings panel, Linked apps with Link app and remove, and the Switch profiles by app switch with its hint. When no profile has a linked app, the hint says the switch does nothing until an app is linked. Delete is disabled for the default profile and for the last profile.
- **Test.** Four-cell readout strip (Live, Detected, Result, Keys sent), paused or off InfoBar, one card of seven button tiles plus extra Raw Input tiles, then a Keys sent card and a Recent events table with Clear. Updates on a 250 ms dispatcher timer; works while paused.
- **Settings.** Vertically centred in tall windows. Appearance (Theme, Language), Behavior (Start with Windows, Show tray notifications, Repeat held shortcuts, Master hotkey with keycaps and Change / Clear) and Data (config path in mono, Open folder, Reset all settings). Row padding is tight so the Data section is visible in the default window.
- **About.** Vertically centred in tall windows and fits in the default window. Brand block (app icon, name, tagline, version and licence chips), description, two-column feature list, facts rows (Engine, Platform, License), Source code / Report an issue links, credits and the build line.
- **Dialogs.** Fluent `ContentDialog`s with the accent on the primary button and right-aligned buttons: info, confirm, text prompt with inline validation, choice, link app (running apps list), shortcut capture (low-level key capture, keycaps) and macro recorder. Esc cancels, Enter confirms.
- **Tray.** `NotifyIcon` with the menu: Open, Enabled, Pause/Resume, Profiles submenu (auto plus per-profile radio), Exit. Close hides to the tray. Start with Windows writes the per-user Run key with `--minimized`.

## Text

All strings stay in `src/MouseMaster.Core/Localization/L.cs` (English and German, same keys and placeholder counts; tested). No middle dots; separators are commas or colons. Plain, short copy. No emoji.

## Screenshots

`docs/design/before/` holds the old WinForms look. `docs/design/after/` and `site/img/` hold the WinUI 3 Mica UI screenshots from the design pass. The capture hook in `MainWindow.xaml.cs` uses PrintWindow (`MM_SHOT_DIR`, `MM_SHOT_THEME`, `MM_SHOT_LANG`, `MM_SHOT_PREFIX`, `MM_SHOT_SIZE`, `MM_SHOT_PAGES`, `MM_SHOT_QUERY`) and renders the window off-screen without moving the pointer or bringing the window to the front.
