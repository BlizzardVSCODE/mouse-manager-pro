# Parity checklist — Mouse Manager, Advanced Mouse Manager, Mouse Manager Pro

Sources studied:

- **Mouse Manager** (free, v2.2, Unlicense): full VB.NET source in `references/mouse-manager-original/` (gitignored study copy). Studied for behaviour only.
- **Advanced Mouse Manager** (paid, v3.0, proprietary): only `README.md` and `LICENSE` are public in `references/advanced-mouse-manager-original/`; no source exists publicly. Its feature list below comes from the public README and the project brief. **No code from the paid app was copied.**
- **Mouse Manager Pro**: this repository.

Status legend:

| Mark | Meaning |
| --- | --- |
| ✅ **Verified** | Covered by an automated test and/or seen working in the UI on this PC |
| 🖱 **Needs real mouse** | Implemented and reachable in the app/engine, but not yet proven with physical hardware |
| 🎁 **Bonus** | Not in the originals (or beyond them) |

## Side-by-side

| Feature | Mouse Manager (free 2.2) | Advanced Mouse Manager (paid 3.0) | Mouse Manager Pro | Status |
| --- | --- | --- | --- | --- |
| Map 4th and 5th mouse buttons to keys | Yes — text fields for button 4 and 5, key names such as `PageUp`, `Disabled`, `Mouse_XButton2` | Yes | Yes — Buttons page, shortcut recorder, hold or tap | ✅ Verified (UI + unit tests); physical X1/X2 press end-to-end: 🖱 |
| Map the wheel click (3rd button) | No | Yes | Yes — button 3, any action | ✅ UI + engine unit tests; physical press: 🖱 |
| Tilt wheel | Mentioned as supported hardware ("Tilt-wheel mouse") | Yes | Yes — tilt left/right = buttons 32/33 | 🖱 Needs real tilt-wheel mouse |
| Hold the mapped keys while the button is held | Yes — `keybd_event` down on button down, up on button up, keyboard-delay timers | Yes | Yes — hold mode, keys down on press and up on release, keys released in reverse | ✅ Integration test 2 (injected input) |
| Auto-repeat while held | Yes — repeats with the Windows keyboard delay | Assumed | Yes — optional **Repeat held shortcuts** setting (350 ms delay, 55 ms interval) | ✅ Engine unit tested; physical hold: 🖱 |
| Disable a button ("Disabled") | Yes — the button does nothing | Yes | Yes — Disable action, press swallowed, nothing sent | ✅ Integration test 3 |
| Pass-through / clear mapping | Yes — "Clear" restores the normal button | Assumed | Yes — pass through (default for unmapped buttons) | ✅ Integration test 6 |
| Sequences of keys typed in order | No (single key per button) | Not documented | Yes — Sequence action with optional pauses | ✅ Integration test 4 |
| Combos (e.g. `Ctrl+Shift+T`) | One key per button (modifiers not tied together) | Not documented | Yes — any combo, modifiers sent first and released in reverse | ✅ Unit + integration tests |
| Media keys | Only through key names | Not documented | Yes — media play/pause, next, previous, volume, mute | ✅ Key catalog unit tests |
| Macros with delays and repeat | No | No | Yes — Macro action, pauses 0–600 000 ms, repeat 1–100 | ✅ Unit tests; playback in a real app: 🖱 |
| Record keys from the keyboard | No | No | Yes — macro recorder dialog; held keys become one combo step, gaps become delays | ✅ Recorder logic unit tested; dialog: 🖱 real keyboard |
| Profiles | Yes — a list of button 4/5 key presets, one enabled at a time | Not documented | Yes — add, rename, duplicate, delete, default profile | ✅ Unit tests + UI |
| Switch profiles from the tray | Tray icon with exit options | Assumed | Yes — tray right-click menu lists profiles, pause, open, exit | 🖱 Tray icon seen; menu clicks not tested |
| Per-app profiles that switch by themselves | No — free profiles are manual presets, not tied to the foreground app | Yes (the paid feature named in the brief) | Yes — link a profile to apps like `chrome.exe`; auto mode switches on foreground change (250 ms watcher) | ✅ Resolver unit tests; real app switch: 🖱 |
| Manual override of auto mode | n/a | Assumed | Yes — pick a profile in the tray; the override clears when the foreground app changes; clear from the Profiles page | ✅ Unit tests; tray click: 🖱 |
| Import / export profiles as JSON | No | No | Yes — export all or one profile, import bundles, single profiles or full configs (max 5 MB, tolerant) | ✅ Storage unit tests; file dialogs: 🖱 |
| Tray icon, runs silently | Yes — tray icon, close hides | Yes | Yes — tray icon, close hides, single instance | ✅ Tray icon seen; hide/exit flows: 🖱 |
| Start with Windows | Registry start with Windows | Yes | Yes — per-user `Run` key, no admin | 🖱 Needs sign-in test |
| Enable/disable master switch | Enable checkbox in options | Assumed | Yes — sidebar switch + tray | ✅ Partially (UI control present); 🖱 toggle effect |
| Master hotkey + pause | No | Not documented | Yes — `Ctrl+Alt+M` (changeable, can be cleared), pause releases held keys; hotkey re-enables when disabled | ✅ Hotkey registers (no startup error); key press in another app: 🖱 |
| Extra buttons 6+ on gaming mice | No | No | 🎁 Raw Input + `HidP_GetUsages`, buttons 6–20 (observed, passed through) | 🖱 Raw Input registers with 1 HID device; 0 raw button events in automated runs |
| Scroll wheel up/down as buttons | No | No | 🎁 Buttons 30/31, tap actions | ✅ Wheel passes through live (Test page); mapped wheel: ✅ integration test 7 |
| Live test page | No | No | 🎁 Live button tiles, handled/passed-through result, keys sent, recent events | ✅ Seen live with real wheel events |
| English and German | English only | English only | 🎁 Instant switch EN/DE, dictionaries kept in parity by tests | ✅ Verified live + unit test |
| Modern UI, dark and light theme | Classic WinForms | Classic WinForms | 🎁 Custom-drawn UI, dark and light palettes, slide transition | ✅ Verified live |
| Single self-contained exe, no admin | .NET Framework 4.0, Authenticode signature check in the original | .NET Framework 4.0 | 🎁 .NET 8, self-contained `win-x64` single file, `asInvoker`, no signature requirement | ✅ Built and launched |
| Robust input handling | `keybd_event` + timers | Unknown | 🎁 `SendInput`, injected input ignored (`LLMHF_INJECTED`), `ReleaseAll` on pause/disable, hook retry, error log | ✅ Integration tests 1–9 |
| Settings and about pages | Options dialog with tabs | Options dialog | 🎁 Settings (theme, language, startup, notifications, repeat, hotkey, data folder) and About page | ✅ UI verified |
| Uninstall / config location | Registry / AppData | AppData | 🎁 Plain JSON at `%APPDATA%\Mouse Manager Pro\config.json`, delete the exe to remove | ✅ File inspected |

## Notes on the originals (from the study copy)

- Free Mouse Manager stores button 4/5 strings and treats the literal value `Disabled` as "do nothing"; its profile list is a set of button-pair presets, **not** per-application switching.
- Free Mouse Manager holds keys with `keybd_event` while the button is down and uses timers based on the system keyboard delay to repeat; it also runs an Authenticode `WinVerifyTrust` check at startup. Mouse Manager Pro does none of that: it uses `SendInput`, ignores injected input, and has no signature requirement.
- Free Mouse Manager's README lists `WinVerifyTrust`, `SetWindowsHookEx`, `CallNextHookEx`, `UnhookWindowsHookEx` and `keybd_event` as its API calls. Mouse Manager Pro uses `SetWindowsHookEx` (only for `WH_MOUSE_LL`, the mouse hook the feature needs), `CallNextHookEx`, `UnhookWindowsHookEx`, `RegisterRawInputDevices` / `GetRawInputData` / `HidP_GetUsages`, and `SendInput`.

## Gaps and open items

| Item | State | Next step |
| --- | --- | --- |
| Physical side buttons, wheel click, tilt, extra buttons end-to-end in a third-party app | Not yet proven with hardware | Run [manual-test-checklist.md](manual-test-checklist.md) |
| Tray menu interactions, Start with Windows, master hotkey in another app, single-instance re-show, elevated windows | Implemented, not exercised by hand | Same checklist |
| Paid app feature parity beyond the public README | The paid app is closed source; only its public description could be compared | Confirm against the paid app's screens if you own it |
| Installer / auto-update | Not planned | Listed under "Later" in the roadmap |
