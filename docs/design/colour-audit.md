# Colour audit and retune - Bench, round 4

Date: 27 Dec 2026. Branch: `ui/colour-pass`. Scope: colour only - no layout or feature changes.

Srijan's note: the colours contrast too hard and read as "AI contrast", and the amber is too loud. The goal is a calm, cohesive, human palette curated like an agency would: low steps between surfaces, one soft accent used sparingly, quiet secondary text and hairlines, no pure black or white, and real accessibility kept.

Tools: 8 read-only audit agents (one slice each), the `ui-ux-pro-max` skill search script (style, colour, UX lookups), and the existing design skills in `.agents/skills` (impeccable, frontend-design, theme-factory). WCAG 2.x ratios were computed with a script from the token hex values.

## What the audit found

### (a) Dark tokens
- Base `#121314` was near-black with a cool blue-grey cast; it fought the warm off-white text. Surface -> surface2 spread was 1.17:1, and surface -> hover 1.20:1, so hover jumped.
- Text `#ECEAE5` on `#18191B` was 14.63:1 - the harsh pair in the complaint.
- Muted `#9B9EA3` was cool and bright (6.92:1 on bg), competing with primary text.
- Border `#2C2F33` was 1.31:1 on surface and StrongBorder `#3E4247` only 1.74:1, so no control edge reached 3:1.
- Primary `#F0A030` was H35 S86% L56% - a lamp amber at 8.19:1 on surface. Warn `#E5A93C` was only 1.03:1 from it, and Accent `#5CC487` was 8.13:1 - two equally loud colours in one window.

### (b) Light tokens
- Surface was pure `#FFFFFF`; bg `#F1F1EE` vs surface was a hard 1.13:1 step. Surface2 `#F7F7F5` sat only 1.07:1 above surface, so inputs and selected rows barely separated.
- StrongBorder `#B9B9B2` was 1.97:1 on surface (under 3:1). The light toggle-off track was hardcoded `#D9D9D3` in `Controls.cs` (1.42:1).
- Light Accent `#2E7D4F` failed on bg (4.46:1). Light Muted in code (`#5A5E64`) drifted from the docs (`#5E6268`).

### (c) Text and secondary text
- Muted text drawn at reduced alpha failed 4.5:1 in both themes: sidebar hint numbers (alpha 130/200, 2.66/4.19 dark, 2.25/3.75 light), title-strip shortcut hint (alpha 190, 4.37/3.37), Test page waiting hint (4.21/3.60), empty "Keys sent" value (3.10/2.62), "last sent" mono (3.70/3.19), and the button-row chevron (2.66/2.25 dark, 2.25 light).
- Inactive Test tile labels were blended 55% toward Text (9.5/11.0) - too close to active text.

### (d) Accent use
- Amber was a fill, not a signal: on the Buttons screen it was visible in 5 solid fills (mode segment, Hold segment, Record shortcut, Record macro, Apply), 4 line marks (nav bar, selected row bar, id badge, chevron, key chip outline) and text. Two "primary" buttons sat on the same panel.
- Brand tile, toggle tracks and the Settings segmented pills repeated the lamp colour. Focus ring was drawn in Primary on top of a Primary selected pill (1.00:1).

### (e) Surfaces, hover/press, hairlines, keycaps
- Hover and press steps were uneven; border was used for both decorative hairlines and control edges, so controls failed 3:1 everywhere.
- Keycap chips used Surface2 fill + Border and vanished on the selected palette row (chip fill = row fill, 1.00:1; only a 1.19-1.45:1 border).
- Danger button border (alpha 120) was 2.40/2.36; macro record box (alpha 140) 2.96/2.89; dialog frame 1.38/1.28; palette frame 1.38/1.28.

### (f) Buttons page and action palette
- Selected row id badge used a third amber tint (alpha 46/30), 4.52:1 in light at 11 px mono.
- Palette selected row chips disappeared into the row. Popup frame dissolved into the dark window.

### (g) Profiles, Test, Settings, About
- Duplicate green "In use now" marks (list + detail header), green on Selected row at 4.70:1 light.
- Profiles row hover was alpha 140 Surface2 (1.05/1.04). Linked-app hover border (Danger alpha 140) was 2.80/2.77.
- Test page used amber as data text ("Keys sent" readout) and 4 colour marks on one active tile; paused banner border alpha 120 was 2.85/2.08.
- About brand tile was full-chroma amber at 56 px; body paragraph in Muted weakened hierarchy.

### (h) Dialogs and tray
- Close button hover was hardcoded `#C42B1C` with a grey glyph (1.99:1 in light) - the only saturated red block in the title strip.
- Tray selected row and window-button hover were barely visible in light (1.07). Tray check glyph colour comes from the system renderer.
- Palette search text box has no focus indicator (not changed in this round; recorded as a known gap).

## Decisions (single source of truth: `src/MouseMaster.App/Theme.cs`)

Design direction: warm graphite in dark, warm paper in light, one soft copper accent. Neutrals carry no blue cast. The accent is used for the primary action, the focus ring, the active/toggle state and one small "here" marker (nav bar, selected row bar, brand tile). Status colours (ok, warn, danger) are desaturated to support, not compete.

### Palette: old -> new

| Token | Dark old | Dark new | Light old | Light new | Role |
| --- | --- | --- | --- | --- | --- |
| bg | #121314 | #171614 | #F1F1EE | #EFEDE8 | window and page background |
| surface | #18191B | #1C1B19 | #FFFFFF | #F8F7F4 | sidebar, panels, rows |
| surface2 | #202225 | #22211E | #F7F7F5 | #F2F0EB | hover fill, inputs, selected row, keycaps |
| hover | #26292D | #282724 | #EAEAE5 | #E8E5DF | hover on filled controls |
| text | #ECEAE5 | #E5E1D9 | #17181A | #1F1E1B | primary text |
| muted | #9B9EA3 | #9C978E | #5A5E64 | #5F5C56 | secondary text |
| border | #2C2F33 | #2E2C28 | #D7D7D1 | #D6D2CA | 1px hairlines |
| strong border | #3E4247 | #706C64 | #B9B9B2 | #8D887F | control edges (>= 3:1), hover borders, dialogs, keycaps |
| primary | #F0A030 | #C0915F | #A84B09 | #90542B | primary action, focus ring, active marker |
| on-primary | #1A1206 | #1B140D | #FFFFFF | #FAF8F3 | text and glyphs on primary |
| primary-soft | #3A2A12 | #2C2219 | #F7E8DA | #F1E8DE | soft accent tint, selected segment, badge |
| accent (ok) | #5CC487 | #7FA58C | #2E7D4F | #3F6E56 | active, running, ok |
| accent-soft | #14301F | #1F2A24 | #E1F0E7 | #E2ECE5 | soft ok tint |
| danger | #F07A6A | #D08A7E | #B42318 | #A83A2C | destructive, errors |
| danger-soft | #341A17 | #2E2220 | #F9E3DF | #F5E4DF | soft danger tint |
| warn | #E5A93C | #BFA57A | #8A5A00 | #7A6030 | paused, attention |

No pure black or pure white remains. One accent hue only; ok/warn/danger are quiet status colours.

### Contrast numbers (WCAG 2.x, new tokens)

| Pair | Dark | Light |
| --- | --- | --- |
| text / bg | 13.87 | 14.25 |
| text / surface | 13.20 | 15.56 |
| text / surface2 | 12.35 | 14.64 |
| text / hover | 11.45 | 13.26 |
| muted / bg | 6.23 | 5.69 |
| muted / surface | 5.93 | 6.22 |
| muted / surface2 | 5.54 | 5.85 |
| muted / hover | 5.14 | 5.30 |
| primary / bg (focus ring) | 6.42 | 5.14 |
| primary / surface (focus ring) | 6.11 | 5.62 |
| primary / surface2 (focus ring) | 5.72 | 5.29 |
| on-primary / primary | 6.47 | 5.67 |
| primary / primary-soft | 5.52 | 4.97 |
| accent / bg | 6.60 | 5.02 |
| accent / surface | 6.28 | 5.48 |
| accent / accent-soft | 5.42 | 4.86 |
| danger / surface | 6.24 | 5.93 |
| danger / danger-soft | 5.58 | 5.16 |
| warn / surface | 7.28 | 5.53 |
| strong border / bg | 3.46 | 3.01 |
| strong border / surface | 3.29 | 3.29 |
| strong border / surface2 | 3.08 | 3.09 |
| border (hairline) / surface | 1.24 | 1.41 |
| surface / bg | 1.05 (old 1.06) | 1.09 (old 1.13) |
| surface2 / surface | 1.07 (old 1.10) | 1.06 (old 1.07) |
| hover / surface2 | 1.08 (old 1.09) | 1.10 (old 1.13) |

Every body and small text pair is >= 4.5:1. Every interactive edge, dialog/palette frame and the 2px focus ring is >= 3:1 in both themes. Body contrast dropped from ~15:1 to ~13-14:1, and surface steps narrowed - calmer without going muddy.

### Accent saturation

| | Old | New |
| --- | --- | --- |
| dark primary | #F0A030, H35 S86% L56% | #C0915F, H30 S43% L56% |
| light primary | #A84B09, H25 S90% L35% | #90542B, H24 S54% L36% |

## Code changes outside Theme.cs (colour only)

All screens still read the same tokens. These edits remove the remaining hardcoded or noisy colour uses found by the audit:

- `Controls.cs`: secondary button rest outline uses StrongBorder (hover keeps the same edge, fill moves one calm step); danger outline alpha 200 (>= 3:1); nav selected icon is Text and only the bar carries the accent; nav hover uses Hover; nav hint numbers use full Muted; toggle off uses Surface2 + StrongBorder (hardcoded `#D9D9D3` removed); segmented selected pill is PrimarySoft + Primary text instead of a solid accent block, and the focus ring stays visible on it; text box rest outline uses StrongBorder.
- `Theme.cs`: keycap outline uses StrongBorder (fill still Surface2, label Muted >= 5.5:1).
- `MainForm.cs`: window-close hover uses the same neutral Hover as the other window buttons (hardcoded `#C42B1C` removed); title-strip shortcut hint uses full Muted.
- `MappingPage.cs`: Record shortcut and Record macro are Secondary (Apply is the one Primary action); selected row id badge uses PrimarySoft + Primary text; row chevron uses full Muted/Text; action field hover uses Hover fill + StrongBorder (no accent on hover); main key chip uses Primary edge.
- `Dialogs.cs`: dialog frame and capture box use StrongBorder; modifier chips use StrongBorder; main chip uses PrimarySoft + Primary edge; macro record box uses Danger alpha 200.
- `ActionPalette.cs`: popup frame uses StrongBorder so it reads against the window behind it.
- `TestPage.cs`: "Keys sent" readout uses Text; waiting hint, empty icon, empty keys and "last sent" use full Muted; active tile glyph uses Text and idle tile labels use Muted; paused banner edge uses Warn alpha 200.
- `ProfilesPage.cs`: row hover uses Hover; linked-app rest edge StrongBorder, hover edge full Danger.
- `TrayService.cs`: selected item uses Hover; menu frame uses StrongBorder.
- `Program.cs` / `AppController.cs`: screenshot hook applies `MM_SHOT_THEME` and `MM_SHOT_LANG` after the config load without saving, so light and German shots can be captured.

## Known gaps (not changed)

- The palette search field has no visible focus indicator (borderless text box inside the popup).
- Disabled controls still fade via alpha and are below 3:1 (disabled controls are exempt from WCAG contrast).
- The tray check glyph colour is drawn by the WinForms system renderer, not a token.
- The "In use now" chip still appears in both the profile list and the detail header (copy/structure, not colour).

## Critic iteration

Two blind critics compared the old shots and the new shots. Both chose the new set (8.5 / 10 against 6 and 6.5) and both said the old set looked closer to an AI template. Both named the same real issue: light-theme keycap and secondary-button outlines were a little heavy. One iteration later, light `StrongBorder` moved from `#858077` to `#8D887F` - softer on paper while every edge stays >= 3:1 on bg, surface and surface2. The dark edge and all other tokens were left unchanged.

## Verification

- All 5 pages + action palette re-shot in dark and light to `docs/design/after/`; German shots checked in both themes (temporary, not committed).
- Unit tests: 127 / 127 pass. Release exe rebuilt and copied to the Desktop.
- Blind critic round: see `docs/design/critics.md` (Round 4).
