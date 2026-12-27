# Mouse Manager Pro 2.0 — Mica UI design

Version 2.0 replaces the custom-drawn WinForms "Bench" look with the official WinUI 3 stack (Windows App SDK 1.7) and the Windows 11 Fluent design system. The goal: the app should look and feel like a first-party Microsoft Store app (Windows Settings, File Explorer, Photos). Features are unchanged.

Stack: .NET 8, WinUI 3 (`Microsoft.WindowsAppSDK` 1.7), unpackaged, self-contained single file. UI code lives in `src/MouseMaster.App`: `MainWindow.xaml(.cs)`, `FluentUi.cs`, `ButtonsPage.cs`, `ProfilesPage.cs`, `TestPage.cs`, `SettingsPage.cs`, `AboutPage.cs`, `Dialogs.cs` (ContentDialogs and the "/" action palette), `TrayService.cs`, `AppController.cs`. The engine in `src/MouseMaster.Core` is unchanged.

## Window and material

- **Mica**: `Window.SystemBackdrop = new MicaBackdrop()` (Windows App SDK), with `DesktopAcrylicBackdrop` as the fallback. No painted or image-based Mica. Page surfaces are transparent, so the real Mica material shows through; cards sit on top as translucent surfaces.
- **Title bar**: `ExtendsContentIntoTitleBar = true` with `SetTitleBar` on a 48 px strip: app icon (16 px) + "Mouse Manager Pro" on the left, the standard Windows 11 caption buttons on the right. Caption button colours follow light/dark and inactive states, with transparent backgrounds. Rounded corners come from Windows (DWM) for the unpackaged window.
- **Size**: default 1340 x 860, minimum 900 x 620 DIP. The minimum is scaled by the monitor scale so 900 means 900 DIP at 125 % and 150 %.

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
- Pane footer: status dot and word (Active / Paused / Off), master hotkey in mono caps, active profile name, Enabled switch, Pause / Resume button (accent when resumed).
- Focus moves to the page after navigation, so the pane toggle has no heavy focus box at rest.

## Theme and colour

- Follows the Windows light/dark setting and the Windows accent colour by default; Settings offers System / Light / Dark.
- One accent only: `UISettings.GetColorValue(Accent)`; accent text is chosen black or white for contrast. There are no extra brand colours or gradients.
- Surfaces (`FluentUi.cs`): translucent card fill and 1 px card stroke, subtle fills for hover, dividers, secondary text, and quiet success / caution / critical status colours taken from the Fluent palette. Light cards are 90 % white with a stronger edge, so they separate clearly from light Mica.
- Typography: Segoe UI Variable (Text / Display via WinUI defaults), sizes 28 page title, 22–24 brand, 18 editor title, 14–15 body, 13 controls, 12 captions, 11 chip hints. Keys, shortcuts and paths use Cascadia Mono with Consolas fallback.
- Keys are shown as Fluent keycap chips (`Ui.KeyCaps`, `Ui.KeyCapElement`): `Ctrl` `Alt` `M` in the pane, `Ctrl+K` on the action field, `Ctrl+Enter` under Apply.
- Spacing follows an 8 px grid: 32 px page padding, 20 px card padding, 16 px card gaps, 8 px row gaps. Card radius 8, chips 4, controls use the Fluent defaults.
- Icons: Segoe Fluent Icons only (`FontIcon`). No emoji.

## Pages

- **Buttons.** Left card: grouped list (Side buttons, Scroll and tilt, Extra buttons) of every mouse button with a mono id badge, name and action summary; selected row shows the accent bar. Right card: button name + ID, action kind `ComboBox` (Shortcut / Sequence / Macro / Disable), action field that opens the palette (shows keycaps or summary plus the Ctrl+K hint), Record shortcut button, Hold / Tap `ComboBox`, hint line. For Sequence / Macro: step list with edit, move up, move down, delete, Add key, Add delay, Record keys, repeat `NumberBox`. Footer is anchored to the bottom of the card: Reset on the left, accent Apply on the right, `Ctrl+Enter` hint below. A profile `ComboBox` in the page header picks the profile to edit.
- **Action palette** (Ctrl+K, `/` or the action field): `ContentDialog` with a search `TextBox`, grouped results (Recent, Common, Media and volume, Browser, Keys and control, Programs and system), a per-group icon, name + description, keycap hint, accent selection bar, Up/Down/Enter/Esc keys, and prompts for Type text, Open program, Open folder and Open URL. All catalog actions are included, plus a custom entry for any typed combo.
- **Profiles.** Left card: New profile (accent), Rename, Duplicate, Delete, the profile list with one badge per row (In use now, or Default), and Import JSON / Export all at the bottom of the card. Right card: profile name, source line, override banner with Back to auto, Use as default and Export, a Mappings card, Linked apps with Link app and remove, and the Switch profiles by app switch with its hint. Fits in the default window without bottom clipping.
- **Test.** Four-cell readout strip (Live, Detected, Result, Keys sent), paused InfoBar, one card of seven button tiles plus extra Raw Input tiles, then a Keys sent card and a Recent events table with Clear. Updates on a 250 ms dispatcher timer; works while paused.
- **Settings.** Vertically centred in tall windows. Appearance (Theme, Language), Behavior (Start with Windows, Show tray notifications, Repeat held shortcuts, Master hotkey with keycaps and Change / Clear) and Data (config path in mono, Open folder, Reset all settings). Row padding is tight so the Data section is visible in the default window.
- **About.** Vertically centred in tall windows and fits in the default window. Brand block (app icon, name, tagline, version and licence chips), description, two-column feature list, facts rows (Engine, Platform, License), Source code / Report an issue links, credits and the build line.
- **Dialogs.** Fluent `ContentDialog`s with the accent on the primary button and right-aligned buttons: info, confirm, text prompt with inline validation, choice, link app (running apps list), shortcut capture (low-level key capture, keycaps) and macro recorder. Esc cancels, Enter confirms.
- **Tray.** `NotifyIcon` with the same menu as before: Open, Enabled, Pause/Resume, Profiles submenu (auto + per-profile radio), Exit. Close hides to the tray. Start with Windows writes the per-user Run key with `--minimized`.

## Text

All strings stay in `src/MouseMaster.Core/Localization/L.cs` (English and German, same keys and placeholder counts; tested). No middle dots; separators are commas or colons. Plain, short copy. No emoji.

## Screenshots

`docs/design/before/` holds the old WinForms look. `docs/design/after/` and `site/img/` hold the WinUI 3 Mica UI screenshots from the design pass (light/dark pages and palette, plus `de-*`, `tall-*` 900 x 1300 and `narrow-*` 900 x 624 variants). The capture hook in `MainWindow.xaml.cs` uses PrintWindow (`MM_SHOT_DIR`, `MM_SHOT_THEME`, `MM_SHOT_LANG`, `MM_SHOT_PREFIX`, `MM_SHOT_SIZE`, `MM_SHOT_PAGES`, `MM_SHOT_QUERY`) and renders the window off-screen without moving the pointer or bringing the window to the front.

## What guided it

- Microsoft Fluent / WinUI 3 design guidance: Mica, NavigationView, ContentDialog, accent buttons, Segoe UI Variable, Segoe Fluent Icons.
- Blind design critics (round 5): both scored the build 7.5–8 / 10 against "does this look like an official Microsoft Store app?". Fixes applied from that pass: About and Profiles fit in the default window, no focus box on the pane toggle at rest, stronger light-theme card edges and dividers, one badge per profile row, bottom-anchored editor footer, per-group palette icons, centred Settings/About on tall windows.
- Earlier "Bench" identity record: [docs/design/colour-audit.md](docs/design/colour-audit.md) and [docs/design/critics.md](docs/design/critics.md).
