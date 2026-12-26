# Mouse Manager Pro — design system ("Bench")

Identity: a bench instrument. Quiet graphite and paper surfaces, hairline rules, one signal colour (amber), compact rows, numbers and key names in a mono face. No gradients, no glow, no floating pill cards.

Tokens (app: `src/MouseMaster.App/Theme.cs`, dashboard: `dashboard/build-dashboard.ps1`):

| Token | Dark | Light | Use |
| --- | --- | --- | --- |
| bg | #121314 | #F1F1EE | window and page background |
| surface | #18191B | #FFFFFF | sidebar, panels, rows |
| surface2 | #202225 | #F7F7F5 | hover fill, inputs, selected row |
| text | #ECEAE5 | #17181A | primary text |
| muted | #9B9EA3 | #5E6268 | secondary text (contrast 5.6:1 dark, 5.9:1 light on surface) |
| border | #2C2F33 | #D7D7D1 | 1px hairlines |
| primary (signal) | #F0A030 | #A84B09 | one primary action, active nav, focus ring |
| onPrimary | #1A1206 | #FFFFFF | text on primary |
| ok | #5CC487 | #2E7D4F | active, running |
| danger | #F07A6A | #B42318 | destructive, errors |
| warn | #E5A93C | #8A5A00 | paused, attention |

Type (Segoe UI Variable Display/Text, Cascadia Mono for keys and data): 11 caption, 12 meta, 13 body-sm, 14 body, 16 item title, 20 panel title, 24 page title. Weights: 400, 600. No bold display > 600.

Spacing: 4/8/12/16/20/24/32. Window: sidebar 224, page padding 24 x 28. Controls 32 (small) / 36 (normal) high. Row height 48. Radius: 6 controls and rows, 8 panels, 4 keycaps. Hairlines 1px.

Icons: 16px stroke icons drawn in code (`IconPainter`), 1.6px stroke. Brand mark: square mouse body split at the wheel, two amber side keys. App icon: graphite tile, off-white body, amber side keys.

States on every control: rest, hover (surface2), pressed (1px down, darker), focused (2px signal ring), disabled (40% alpha). Transitions 120-160 ms ease-out, none on page change beyond a 6px settle.

Keyboard: focus rings always visible for keyboard users. Shortcuts shown as keycaps: Ctrl+Alt+M pause, Ctrl+1..5 pages, Ctrl+Enter apply, Esc cancel dialogs.

Copy: plain, short, specific. No marketing words, no exclamation marks, no emoji. Errors say what failed and what to do.
