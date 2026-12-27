# Mouse Manager Pro — design system ("Bench")

Identity: a bench instrument. Warm graphite and plain paper surfaces, hairline rules, one soft copper signal colour, compact rows, keys and numbers in a mono face. No gradients, no glow, no floating pill cards. Full record: [docs/design/README.md](docs/design/README.md); colour audit and round 4 retune: [docs/design/colour-audit.md](docs/design/colour-audit.md).

Tokens (app: `src/MouseMaster.App/Theme.cs`, dashboard: `dashboard/build-dashboard.ps1`):

| Token | Dark (round 4) | Light (round 4) | Previous (dark / light) | Use |
| --- | --- | --- | --- | --- |
| bg | #171614 | #EFEDE8 | #121314 / #F1F1EE | window and page background |
| surface | #1C1B19 | #F8F7F4 | #18191B / #FFFFFF | sidebar, panels, rows |
| surface2 | #22211E | #F2F0EB | #202225 / #F7F7F5 | hover fill, inputs, selected row, keycaps |
| hover | #282724 | #E8E5DF | #26292D / #EAEAE5 | hover on filled controls |
| text | #E5E1D9 | #1F1E1B | #ECEAE5 / #17181A | primary text |
| muted | #9C978E | #5F5C56 | #9B9EA3 / #5A5E64 | secondary text (>= 4.5:1 on bg, surface, surface2 and hover in both themes) |
| border | #2E2C28 | #D6D2CA | #2C2F33 / #D7D7D1 | 1px hairlines (decorative, quiet) |
| strong border | #706C64 | #8D887F | #3E4247 / #B9B9B2 | control edges (>= 3:1), keycap chips, dialog and palette frames |
| primary (signal) | #C0915F | #90542B | #F0A030 / #A84B09 | one primary action, focus ring, active marker |
| on-primary | #1B140D | #FAF8F3 | #1A1206 / #FFFFFF | text and glyphs on the signal (>= 4.5:1) |
| primary-soft | #2C2219 | #F1E8DE | #3A2A12 / #F7E8DA | soft signal tint, selected segment, selected row badge |
| ok (accent) | #7FA58C | #3F6E56 | #5CC487 / #2E7D4F | active, running, ok |
| ok-soft | #1F2A24 | #E2ECE5 | #14301F / #E1F0E7 | soft ok tint |
| danger | #D08A7E | #A83A2C | #F07A6A / #B42318 | destructive, errors |
| danger-soft | #2E2220 | #F5E4DF | #341A17 / #F9E3DF | soft danger tint |
| warn | #BFA57A | #7A6030 | #E5A93C / #8A5A00 | paused, attention |

No pure black or pure white. One accent hue only; ok, warn and danger are quiet status colours. Neutral surface steps are narrow (dark surface/bg 1.05, surface2/surface 1.07; light 1.09 and 1.06). Full contrast table: [docs/design/colour-audit.md](docs/design/colour-audit.md).

Type (Segoe UI Variable Display/Text, Cascadia Mono for keys and data): 24 page title bold, 18 panel title bold, 14.5 item title bold, 13.5 body, 12.5 small, 11 caption, 12 mono, 11 keycap mono.

Spacing: 4/8/12/16/20/24/32. Window: sidebar 224 px, title strip 40 px, page padding 24 px top and 28 px sides. Controls 34 px high, 30 px small. Row height 48 px. Radius: 6 controls and rows, 8 panels, 4 keycaps. Hairlines 1 px.

Icons: 16 px stroke icons drawn in code (`IconPainter`), 1.6 px stroke. Brand mark: copper tile with a dark mouse body, wheel slit and two side keys (`Brand.DrawMark`). App icon: the same drawing at nine sizes (`tools/make-icon.ps1` -> `src/MouseMaster.App/assets/mousemaster.ico`).

States on every control: rest (1 px strong-border edge on interactive controls), hover (hover or surface2 fill, same edge), pressed (1 px down, darker), focused (2 px signal ring via `Ui.FocusRing`), disabled (faded). Fades are about 120 ms. Page change settles 6 px, nothing else moves.

Keyboard: focus rings stay visible for keyboard users. Shortcuts are shown as keycap chips (`Ui.DrawKeyCaps`, `Ui.KeyCap`): Ctrl+Alt+M pause in the sidebar, Ctrl+1..5 page keys in the sidebar and title strip, Ctrl+Enter apply and Esc cancel in dialogs.

Copy: plain, short, specific. No marketing words, no exclamation marks, no emoji. Errors say what failed and what to do.
