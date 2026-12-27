# Design record — Bench

Mouse Manager Pro is a small tool that sits between a mouse and the rest of Windows. It should feel like a good piece of bench equipment: calm, exact and easy to read at a glance. The identity is called **Bench**.

## Philosophy

A remapper is used for seconds at a time, often in the middle of other work. So the interface gets out of the way. It does not decorate; it labels, groups and shows state. Surfaces are quiet: graphite in the dark theme, plain paper in the light theme. Nothing glows, nothing floats on a gradient, and there is only one loud colour in the whole window. That colour is a signal: amber. It marks the active page, the one primary action, the selected row and the keyboard focus ring. When you see amber, it means "here" or "this".

Form follows the object being configured. A mouse has two main parts, the body and the keys, and the brand mark is built from the same two shapes: a rounded mouse body with a wheel slit and two side keys, cut into an amber tile. The same mark is the app icon, drawn at nine sizes, and the icon in the sidebar. One shape, one meaning.

Colour is spent like ink. Text is warm off-white on graphite, or near-black on paper. Lines are one pixel hairlines, never shadows that try to lift things off the page. Panels are flat rectangles with an 8 pixel radius, controls and rows use 6. Selected rows get a lighter fill and a 3 pixel amber bar on the left edge, so the eye finds the current row without a second look.

Rhythm comes from an 8 point grid. Page titles are 24 pixels, section and panel titles 18 and 14.5, body text 13.5, meta text 12.5, captions 11. Keys, shortcuts and numbers use a mono face so `Ctrl+Alt+M` and `PageUp` read as data, not prose. Keyboard keys are drawn as small keycaps, the same chip everywhere: in the sidebar, next to a shortcut, inside hints. States are plain and consistent: hover is one step lighter, press moves down one pixel and darkens, focus draws a 2 pixel amber ring, disabled fades. Each change is short, about 120 milliseconds, so the interface answers at once and then stays still.

It is a tool made for one job: changing what a mouse button does, without getting in the way. Every screen earns its space: what the button does now, what it can do, and what key gets you there.

## Tokens

Code: `src/MouseMaster.App/Theme.cs` (`Theme.Dark`, `Theme.Light`, `Space`, `Ui`, `Brand`), dashboard: `dashboard/build-dashboard.ps1`.

| Token | Dark | Light | Use |
| --- | --- | --- | --- |
| bg | #121314 | #F1F1EE | window and page background |
| surface | #18191B | #FFFFFF | sidebar, panels, rows |
| surface2 | #202225 | #F7F7F5 | hover fill, inputs, selected row, keycaps |
| hover | #26292D | #EAEAE5 | hover on filled controls |
| text | #ECEAE5 | #17181A | primary text |
| muted | #9B9EA3 | #5E6268 | secondary text |
| border | #2C2F33 | #D7D7D1 | 1px hairlines |
| strong border | #3E4247 | #B9B9B2 | hover borders |
| primary (signal) | #F0A030 | #A84B09 | primary action, active nav, focus ring |
| on primary | #1A1206 | #FFFFFF | text and glyphs on signal |
| ok (accent) | #5CC487 | #2E7D4F | active, running, valid |
| danger | #F07A6A | #B42318 | destructive, errors |
| warn | #E5A93C | #8A5A00 | paused, attention |
| primary soft | #3A2A12 | #F7E8DA | soft tint for selected panels |
| accent soft | #14301F | #E1F0E7 | soft tint for ok |
| danger soft | #341A17 | #F9E3DF | soft tint for danger |

Text contrast: body text and muted text pass 4.5:1 on background and surface in both themes; the signal passes 4.5:1 as text on both backgrounds and carries dark text in dark mode, white text in light mode.

## Type and spacing

- Families: Segoe UI Variable Display (falls back to Segoe UI) for all UI text. Cascadia Mono (falls back to Cascadia Code, Consolas) for keys, shortcuts, paths and log lines.
- Scale: 24 page title (bold), 18 panel title (bold), 14.5 item title (bold), 13.5 body, 12.5 small, 11 caption, 12 mono, 11 keycap mono.
- Spacing: 4, 8, 12, 16, 20, 24, 32. Window: sidebar 224 px, title strip 40 px, page padding 24 px top, 28 px sides. Controls 34 px (30 small). Radius: 6 controls and rows, 8 panels, 4 keycaps. Hairlines 1 px.
- Icons: 16 px stroke icons drawn in code in `IconPainter` at 1.6 px. No emoji, no icon fonts, no bitmap icons except the app `.ico`.

## Old look and new look

| Area | Before | After (Bench) |
| --- | --- | --- |
| Brand mark | blue-to-green gradient tile with a dark mouse | amber tile, mouse body with wheel slit and two side keys; same drawing in sidebar, About and the app icon |
| Primary colour | indigo blue (#4C8DFF), green accent, blue-black background | warm graphite or paper neutrals and one amber signal (#F0A030 / #A84B09) |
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
After: `docs/design/after/` — the same five files, rendered by the app's `MM_SHOT_DIR` capture hook after the Bench work. They are generated by the app itself, so every build can refresh them.

Design artifact (Freebuff): **Mouse Manager Pro — Bench identity** — three boards (Buttons dark, Test dark, Settings light) with the tokens above.

## What guided it

- **impeccable** (pbakaus/impeccable): modes and craft floor; Operate mode means scanability, consistency and the real usage scene come first; one accent, strict hierarchy, no slop patterns.
- **frontend-design** (anthropic/skills): pick one subject-specific direction instead of defaults; the brand comes from the object (mouse body and keys); plain, user-facing copy; restraint, one bold element.
- **canvas-design** (anthropic/skills): write the visual philosophy first, then build to it.
- **theme-factory** (anthropic/skills): theme kit idea; Bench uses a custom dark/light pair derived from the product, not a stock preset.
- **design-an-interface** (TerminalSkills/skills): alternatives before code; the sidebar, page header and button rows were compared as shapes before one was chosen.
- **Freebuff design style pack `data-dense`**: neutral surfaces, 1 px bordered panels, compact tabular type, mono for ids, colour only on status and actions; installed and then given the Bench tokens and brand mark.
