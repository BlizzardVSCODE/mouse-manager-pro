# Mouse Manager Pro — design system ("Bench")

Identity: a bench instrument. Warm graphite and plain paper surfaces, hairline rules, one amber signal colour, compact rows, keys and numbers in a mono face. No gradients, no glow, no floating pill cards. Full record: [docs/design/README.md](docs/design/README.md).

Tokens (app: `src/MouseMaster.App/Theme.cs`, dashboard: `dashboard/build-dashboard.ps1`):

| Token | Dark | Light | Use |
| --- | --- | --- | --- |
| bg | #121314 | #F1F1EE | window and page background |
| surface | #18191B | #FFFFFF | sidebar, panels, rows |
| surface2 | #202225 | #F7F7F5 | hover fill, inputs, selected row, keycaps |
| hover | #26292D | #EAEAE5 | hover on filled controls |
| text | #ECEAE5 | #17181A | primary text |
| muted | #9B9EA3 | #5E6268 | secondary text (at least 4.5:1 on bg and surface in both themes) |
| border | #2C2F33 | #D7D7D1 | 1px hairlines |
| strong border | #3E4247 | #B9B9B2 | hover borders |
| primary (signal) | #F0A030 | #A84B09 | one primary action, active nav, focus ring |
| on-primary | #1A1206 | #FFFFFF | text and glyphs on the signal |
| primary-soft | #3A2A12 | #F7E8DA | soft signal tint |
| ok (accent) | #5CC487 | #2E7D4F | active, running, ok |
| ok-soft | #14301F | #E1F0E7 | soft ok tint |
| danger | #F07A6A | #B42318 | destructive, errors |
| danger-soft | #341A17 | #F9E3DF | soft danger tint |
| warn | #E5A93C | #8A5A00 | paused, attention |

Type (Segoe UI Variable Display/Text, Cascadia Mono for keys and data): 24 page title bold, 18 panel title bold, 14.5 item title bold, 13.5 body, 12.5 small, 11 caption, 12 mono, 11 keycap mono.

Spacing: 4/8/12/16/20/24/32. Window: sidebar 224 px, title strip 40 px, page padding 24 px top and 28 px sides. Controls 34 px high, 30 px small. Row height 48 px. Radius: 6 controls and rows, 8 panels, 4 keycaps. Hairlines 1 px.

Icons: 16 px stroke icons drawn in code (`IconPainter`), 1.6 px stroke. Brand mark: amber tile with a dark mouse body, wheel slit and two side keys (`Brand.DrawMark`). App icon: the same drawing at nine sizes (`tools/make-icon.ps1` -> `src/MouseMaster.App/assets/mousemaster.ico`).

States on every control: rest, hover (surface2 or hover), pressed (1 px down, darker), focused (2 px signal ring via `Ui.FocusRing`), disabled (faded). Fades are about 120 ms. Page change settles 6 px, nothing else moves.

Keyboard: focus rings stay visible for keyboard users. Shortcuts are shown as keycap chips (`Ui.DrawKeyCaps`, `Ui.KeyCap`): Ctrl+Alt+M pause in the sidebar, Ctrl+1..5 page keys in the sidebar and title strip, Ctrl+Enter apply and Esc cancel in dialogs.

Copy: plain, short, specific. No marketing words, no exclamation marks, no emoji. Errors say what failed and what to do.
