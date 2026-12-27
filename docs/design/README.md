# Design record — Mica UI (2.0) and Bench (1.0)

## 2.0 — Mica UI (WinUI 3)

Version 2.0 replaces the custom-drawn WinForms Bench identity with the official Windows App SDK / WinUI 3 stack and the real Windows 11 Mica material. The full record (stack, window, navigation, theme, pages, dialogs, text) is in [DESIGN.md](../../DESIGN.md). The Bench sections below describe version 1.0 and are kept as history.

The design pass was reviewed by two blind critics against the question "does this look like an official Microsoft Store Windows 11 app?". They scored it 7.5 and 8 out of 10. Fixes applied from that pass: About and Profiles fit inside the default window, no heavy focus box on the pane toggle at rest, stronger light-theme card edges and dividers, one badge per profile row, bottom-anchored editor footer on the Buttons page, per-group icons in the action palette, and Settings/About vertically centred in tall windows.

Screenshots in `after/` and `site/img/`: `light-*` / `dark-*` pages and palette, `de-light-*` / `de-dark-*` German, `tall-*` (900 x 1300), `narrow-*` (900 x 624, pane collapsed to icons).

---

# Bench (1.0, WinForms)

Mouse Manager Pro is a small tool that sits between a mouse and the rest of Windows. It should feel like a good piece of bench equipment: calm, exact and easy to read at a glance. The identity is called **Bench**.

## Philosophy

A remapper is used for seconds at a time, often in the middle of other work. So the interface gets out of the way. It does not decorate; it labels, groups and shows state. Surfaces are quiet: warm graphite in the dark theme, warm plain paper in the light theme. Nothing glows, nothing floats on a gradient, and there is one accent in the whole window. That colour is a signal: soft copper. It marks the one primary action, the keyboard focus ring and one small "here" marker (active page bar, selected row bar, brand tile). When you see copper, it means "here" or "this". Status colours are desaturated so they support, not compete.

Form follows the object being configured. A mouse has two main parts, the body and the keys, and the brand mark is built from the same two shapes: a rounded mouse body with a wheel slit and two side keys, cut into a copper tile. The same mark is the app icon, drawn at nine sizes, and the icon in the sidebar. One shape, one meaning.

Colour is spent like ink. Text is warm off-white on graphite, or near-black on paper. Lines are one pixel hairlines, never shadows that try to lift things off the page. Panels are flat rectangles with an 8 pixel radius, controls and rows use 6. Selected rows get a lighter fill, a soft-copper badge and a 3 pixel copper bar on the left edge, so the eye finds the current row without a second look.

Rhythm comes from an 8 point grid. Page titles are 24 pixels, section and panel titles 18 and 14.5, body text 13.5, meta text 12.5, captions 11. Keys, shortcuts and numbers use a mono face so `Ctrl+Alt+M` and `PageUp` read as data, not prose. Keyboard keys are drawn as small keycaps, the same chip everywhere: in the sidebar, next to a shortcut, inside hints. States are plain and consistent: hover is one step lighter, press moves down one pixel and darkens, focus draws a 2 pixel copper ring, disabled fades. Each change is short, about 120 milliseconds, so the interface answers at once and then stays still.

It is a tool made for one job: changing what a mouse button does, without getting in the way. Every screen earns its space: what the button does now, what it can do, and what key gets you there.

## Tokens

Code: `src/MouseMaster.App/Theme.cs` (`Theme.Dark`, `Theme.Light`, `Space`, `Ui`, `Brand`), dashboard: `dashboard/build-dashboard.ps1`.

| Token | Dark | Light | Use |
| --- | --- | --- | --- |
| bg | #171614 | #EFEDE8 | window and page background |
| surface | #1C1B19 | #F8F7F4 | sidebar, panels, rows |
| surface2 | #22211E | #F2F0EB | hover fill, inputs, selected row, keycaps |
| hover | #282724 | #E8E5DF | hover on filled controls |
| text | #E5E1D9 | #1F1E1B | primary text |
| muted | #9C978E | #5F5C56 | secondary text |
| border | #2E2C28 | #D6D2CA | 1px hairlines |
| strong border | #706C64 | #8D887F | control edges (>= 3:1), keycaps, dialog frames |
| primary (signal) | #C0915F | #90542B | primary action, focus ring, active marker |
| on primary | #1B140D | #FAF8F3 | text and glyphs on signal |
| ok (accent) | #7FA58C | #3F6E56 | active, running, valid |
| danger | #D08A7E | #A83A2C | destructive, errors |
| warn | #BFA57A | #7A6030 | paused, attention |
| primary soft | #2C2219 | #F1E8DE | soft tint for selected segment and badge |
| accent soft | #1F2A24 | #E2ECE5 | soft tint for ok |
| danger soft | #2E2220 | #F5E4DF | soft tint for danger |

Round 4 (27 Dec 2026): the palette was retuned after Srijan's feedback that the old tones had harsh "AI contrast" and the amber was too loud. The accent is now a softer copper, the neutrals are warm and closer together, and there is no pure white. Old hex values, audit findings, decisions and the full contrast table are in [colour-audit.md](colour-audit.md); the old table is also kept in `DESIGN.md`.

Text contrast: body and muted text pass 4.5:1 on background, surface, surface2 and hover in both themes; the signal passes 4.5:1 as text on bg, surface and surface2 and carries on-primary text at 6.47:1 (dark) and 5.67:1 (light). Interactive edges and the focus ring pass 3:1 in both themes.

## Type and spacing

- Families: Segoe UI Variable Display (falls back to Segoe UI) for all UI text. Cascadia Mono (falls back to Cascadia Code, Consolas) for keys, shortcuts, paths and log lines.
- Scale: 24 page title (bold), 18 panel title (bold), 14.5 item title (bold), 13.5 body, 12.5 small, 11 caption, 12 mono, 11 keycap mono.
- Spacing: 4, 8, 12, 16, 20, 24, 32. Window: sidebar 224 px, title strip 40 px, page padding 24 px top, 28 px sides. Controls 34 px (30 small). Radius: 6 controls and rows, 8 panels, 4 keycaps. Hairlines 1 px.
- Icons: 16 px stroke icons drawn in code in `IconPainter` at 1.6 px. No emoji, no icon fonts, no bitmap icons except the app `.ico`.

## Old look and new look

| Area | Before | After (Bench) |
| --- | --- | --- |
| Brand mark | blue-to-green gradient tile with a dark mouse | amber tile, mouse body with wheel slit and two side keys; same drawing in sidebar, About and the app icon |
| Primary colour | indigo blue (#4C8DFF), green accent, blue-black background | warm graphite or paper neutrals and one soft copper signal (#C0915F / #90542B; earlier amber #F0A030 / #A84B09) |
| Surfaces | large rounded cards with soft borders and a glow behind the status dot | flat panels with 1 px hairlines, 8 px radius, no glow |
| Type | 32 px bold page titles, mixed sizes | one scale: 24 / 18 / 14.5 / 13.5 / 12.5 / 11, mono for keys and numbers |
| Sidebar | pill-shaped nav buttons, dark card at the bottom | compact rows with key hints (1-5), selected row with amber bar, plain status block under a hairline |
| Key names | plain text, one letter size | keycap chips: `Ctrl` `Alt` `M` beside the status row |
| Controls | hover and press only | rest, hover, press, focus ring, disabled, with short fades |
| Keys | none shown | Ctrl+1-5 pages (shown in the title strip and sidebar), Ctrl+Alt+M pause shown in the sidebar |

## Screens

- **Buttons.** The working screen. Left: button rows grouped by side buttons, scroll and tilt, and extra raw buttons. Right: the selected button's setting in a flat panel: what kind of action (Shortcut, Sequence, Macro, Disable), the key or keys as keycaps, Hold or Tap, and Apply. The footer shows the keyboard hint next to the primary action. Empty and error states use the same panel with one plain sentence.
- **Profiles.** Left: profile rows, each with name, mapped count and a short summary line; the active profile carries an "In use now" chip. Below the list: New, Rename, Duplicate, Delete, Import, Export. Right: details of the selected profile: mapped buttons, default action, switching by app, linked apps, and the export action.
- **Test.** An instrument readout. Top row: one compact tile per mouse button, each showing the button id (mono), name and state. Left panel: keys sent, in mono. Right panel: recent events as a small table (detected, result, keys sent). It works while paused and says so.
- **Settings.** Groups as rows in one panel each: Appearance (theme, language), Behaviour (start with Windows, notifications, repeat held shortcuts, master hotkey with keycaps and Change / Clear), Data (config path in mono, Reset all settings, Open folder).
- **About.** Brand sheet: mark, name, version and licence, one paragraph of what the tool does, a short "What it can do" list, and a small facts table (engine, platform, licence, credits).
- **Tray and dialogs.** Dialogs use the same surface, hairline, button kinds and keycaps; Esc cancels, Enter confirms. The tray menu is the same palette and plain labels.

## Screenshots

Before: `docs/design/before/` — `buttons.png`, `profiles.png`, `test.png`, `settings.png`, `about.png` (old look, taken from `main` before the redesign).
After: `docs/design/after/` — the same five pages plus the action palette, in dark and light, rendered by the app's `MM_SHOT_DIR` capture hook. Round 4 re-shot all twelve files after the colour retune. The hook also accepts `MM_SHOT_THEME` and `MM_SHOT_LANG` so dark/light and English/German can be captured without saving the config.

Design artifact (Freebuff): **Mouse Manager Pro — Bench identity** — three boards (Buttons dark, Test dark, Settings light) with the tokens above.

## What guided it

- **impeccable** (pbakaus/impeccable): modes and craft floor; Operate mode means scanability, consistency and the real usage scene come first; one accent, strict hierarchy, no slop patterns.
- **frontend-design** (anthropic/skills): pick one subject-specific direction instead of defaults; the brand comes from the object (mouse body and keys); plain, user-facing copy; restraint, one bold element.
- **canvas-design** (anthropic/skills): write the visual philosophy first, then build to it.
- **theme-factory** (anthropic/skills): theme kit idea; Bench uses a custom dark/light pair derived from the product, not a stock preset.
- **design-an-interface** (TerminalSkills/skills): alternatives before code; the sidebar, page header and button rows were compared as shapes before one was chosen.
- **Freebuff design style pack `data-dense`**: neutral surfaces, 1 px bordered panels, compact tabular type, mono for ids, colour only on status and actions; installed and then given the Bench tokens and brand mark.
- **UI/UX Pro Max** (nextlevelbuilder, MIT): installed in `.agents/skills/ui-ux-pro-max`; its Python search script was used for style, colour-palette and UX-guideline lookups (minimalism/Swiss-style restraint; 4.5:1 text contrast; 3:1 focus and UI-edge contrast; no colour-only state).
- **Round 4 audit** (27 Dec 2026): eight parallel read-only agents audited dark tokens, light tokens, text contrast, accent use, surfaces/keycaps, Buttons + palette, the other pages, and dialogs/tray. Findings and decisions: [colour-audit.md](colour-audit.md). Blind critic round 4: [critics.md](critics.md).
