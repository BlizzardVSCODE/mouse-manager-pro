# GitHub issues (ready to create)

`gh auth status` is **not logged in** on this PC, so no issues exist on GitHub yet. The texts below are ready to paste or create with `gh issue create` (see [PUSH.md](PUSH.md)). Suggested labels are listed per issue; create them first with `gh label create`.

---

## Issue 1 — Map mouse side buttons to any keyboard shortcut

**Labels:** `feature`, `engine`, `ui`, `priority: high`

**Body**
The core feature: pressing a mouse button should send a keyboard shortcut instead of the original button action.

- Buttons: 3 (wheel click), 4 (X1), 5 (X2), 6–20 (Raw Input), 30/31 (wheel up/down), 32/33 (tilt left/right).
- Shortcut: one key, a combo such as `Ctrl+Shift+T`, or a media key (play/pause, next, previous, volume, mute).
- Modes: **Hold** (keys down while the button is held) or **Tap** (one tap per press).
- The original press is swallowed by the low-level hook and the mapping is sent with `SendInput`.

**Acceptance criteria**
- [ ] Shortcut recorder captures a combo and displays it as key chips.
- [ ] Hold mode sends key-down on press and key-up on release, modifiers first, released in reverse.
- [ ] Tap mode sends one tap per press.
- [ ] Invalid or empty shortcuts cannot be applied and show a message.
- [ ] Unmapped buttons pass through untouched.
- [ ] Covered by unit tests and the integration runner (held combo test).

---

## Issue 2 — Disable a mouse button

**Labels:** `feature`, `engine`

**Body**
A button set to **Disable** must do nothing at all: the press is swallowed and no keys are sent.

**Acceptance criteria**
- [ ] Disable action can be chosen in the editor and shown in the button list.
- [ ] Press and release of a disabled button are swallowed.
- [ ] Integration test: "Disabled button is swallowed and sends nothing".

---

## Issue 3 — Sequences and macros with delays and repeat

**Labels:** `feature`, `engine`, `ui`

**Body**
Beyond a single shortcut: buttons can type a list of keys in order (**Sequence**) or play a repeatable macro (**Macro**).

- Steps: keys/combos and pauses (0–600 000 ms).
- Reorder steps with up/down, delete, double-click to edit.
- Repeat 1–100 for macros and sequences.
- **Record from keyboard**: held keys become one combo step; gaps longer than the threshold become pause steps.

**Acceptance criteria**
- [ ] Sequence plays steps in order with delays.
- [ ] Macro repeats the full step list N times.
- [ ] Recorder turns held keys into one combo step and gaps into delays.
- [ ] Validation: at least one step, delays in range, repeat 1–100.
- [ ] Unit tests for recorder, validator and engine playback; integration test for sequence playback.

---

## Issue 4 — Profiles with JSON import and export

**Labels:** `feature`, `storage`, `ui`

**Body**
A profile is a full set of button mappings. Users need to create, rename, duplicate and delete profiles, pick the default, and move profiles between PCs.

**Acceptance criteria**
- [ ] Add, rename, duplicate and delete; the last remaining profile cannot be deleted.
- [ ] Use as default; active profile shown in the sidebar and tray.
- [ ] Export all profiles or the selected one as JSON (`format: "MouseMaster.Profiles"`).
- [ ] Import bundles, single profiles, profile arrays and full config files; new ids and unique names; invalid actions dropped with warnings; files over 5 MB rejected.
- [ ] Config persists to `%APPDATA%\Mouse Manager Pro\config.json`.

---

## Issue 5 — Per-app profiles with automatic switching and manual override

**Labels:** `feature`, `app-matching`, `ui`

**Body**
The paid "Advanced Mouse Manager" feature: link a profile to an app (e.g. `chrome.exe`) and let the active profile follow the app in front.

- Auto mode: a profile linked to the foreground app wins; otherwise the default profile.
- Manual override: choosing a profile in the tray in auto mode overrides until the foreground app changes.
- Clear override from the Profiles page.

**Acceptance criteria**
- [ ] Link/unlink apps on the Profiles page; linking an app already linked elsewhere moves it with a notice.
- [ ] Foreground watcher (250 ms) triggers the linked profile.
- [ ] Override is cleared when the foreground process changes; "Back to auto" clears it immediately.
- [ ] Unit tests for `AppMatcher`, `ProfileResolver.Resolve`, `OnForegroundChanged`, `SelectManually`, `DescribeSource`.

---

## Issue 6 — Tray icon, Start with Windows and enable toggle

**Labels:** `feature`, `tray`, `ui`

**Body**
The app runs silently in the tray with a right-click menu, can start with Windows and can be switched on and off.

**Acceptance criteria**
- [ ] Tray icon with menu: pause/resume, profiles (radio), open, exit; tooltip shows status and profile.
- [ ] Closing the window hides to tray; Exit asks for confirmation and releases keys.
- [ ] "Start with Windows" writes/removes the per-user `Run` entry with `--minimized` (no admin).
- [ ] Enable toggle in the sidebar and tray; disabled = all buttons pass through.
- [ ] Single instance: a second start shows the running instance's window.

---

## Issue 7 — Master hotkey and pause

**Labels:** `feature`, `engine`, `ui`

**Body**
A global hotkey (default `Ctrl+Alt+M`) pauses and resumes remapping from anywhere.

**Acceptance criteria**
- [ ] Hotkey registered with `RegisterHotKey` (`MOD_NOREPEAT`); failure shows a notification and keeps the old hotkey.
- [ ] Hotkey can be changed or cleared in Settings; empty clears it.
- [ ] Pause releases all held keys and cancels running macro tasks; paused buttons pass through.
- [ ] When disabled, the hotkey re-enables the app instead.
- [ ] Sidebar and tray show the paused state.

---

## Issue 8 — Scroll wheel and wheel tilt actions

**Labels:** `feature`, `engine`

**Body**
Bonus over the originals: the scroll wheel and tilt are buttons too.

- 30 = wheel up, 31 = wheel down, 32 = tilt left, 33 = tilt right.
- Wheel notches are always tap-style (no hold).
- A mapped wheel notch is swallowed so the app does not scroll.

**Acceptance criteria**
- [ ] Wheel up/down/tilt appear in the Buttons page under "Scroll and tilt".
- [ ] Mapping a wheel direction sends the action and stops scrolling.
- [ ] Integration test: "Scroll wheel notch triggers a mapped sequence".

---

## Issue 9 — Gaming-mouse buttons 6+ via Raw Input

**Labels:** `feature`, `engine`, `hardware`

**Body**
Many gaming mice report extra buttons only through HID reports. Mouse Manager Pro registers for Raw Input and parses HID button usages.

**Acceptance criteria**
- [ ] Raw Input registered on a message-only window (`RIDEV_INPUTSINK`, mouse usage page 1 / usage 2).
- [ ] HID button usages mapped to buttons 6–20 via `HidP_GetUsages`.
- [ ] Raw buttons are observed and passed through (not swallowed).
- [ ] Test page shows a tile for raw buttons when they are pressed.
- [ ] Integration runner reports Raw Input registration and HID device count.
- [ ] **Needs real mouse:** verify with a gaming mouse that exposes extra buttons over HID.

---

## Issue 10 — Robust hook engine (WH_MOUSE_LL + SendInput)

**Labels:** `engine`, `safety`

**Body**
The engine must never leave keys stuck, never react to its own injected input, and survive hook limits.

**Acceptance criteria**
- [ ] `WH_MOUSE_LL` installed on a dedicated STA thread with a message-only window; hook can be stopped and restarted.
- [ ] Injected mouse input (`LLMHF_INJECTED`) is ignored unless the test runner enables `processInjected`.
- [ ] Held state tracked per button; `ReleaseAll()` releases held keys once on pause, disable, exit and hook stop.
- [ ] Hook installation failure surfaces `LastError`/`HookError`, shows a hint, and is retried on show/resume.
- [ ] Unit tests for the engine (95+ tests) and integration runner 9/9.

---

## Issue 11 — Test page with live button and key events

**Labels:** `feature`, `ui`, `testing`

**Body**
A page that shows what Mouse Manager Pro detects and sends, so users can debug mappings.

**Acceptance criteria**
- [ ] Tiles for X1, X2, middle, wheel up/down, tilt left/right (plus raw buttons when seen) with press counts and idle/down status.
- [ ] Recent events list: time, detected button, result (Handled / Passed through), keys sent or action summary.
- [ ] Keys-sent card with the last combo as chips.
- [ ] Works while paused (shows what would happen).
- [ ] Clear button.
- [ ] Verified live with real wheel events.

---

## Issue 12 — English and German UI, settings page and about page

**Labels:** `feature`, `l10n`, `ui`

**Body**
Full translation, appearance and behaviour settings, and an about page.

**Acceptance criteria**
- [ ] All strings go through `L.T`/`L.F`; English and German dictionaries have identical keys and placeholder counts (unit test).
- [ ] Language switch rebuilds the UI instantly, including tray menu.
- [ ] Settings: theme (system/dark/light), language, start with Windows, notifications, repeat held shortcuts, hotkey, data folder, reset all settings.
- [ ] About: version pill, feature list, engine, platform, license, credits.
- [ ] Old and new settings pages and the tray/menu labels are translated when the language changes.

---

## Issue 13 — Dark and light custom-drawn UI (design to implementation)

**Labels:** `ui`, `design`

**Body**
The UI must not look like default WinForms. All screens are designed in the Freebuff design artifact "Mouse Manager Pro — App Screens" (6 boards) and implemented with custom-drawn controls.

**Acceptance criteria**
- [ ] Palettes and tokens for dark and light; custom title strip, sidebar with live status card, window buttons, rounded corners, resize hit-testing.
- [ ] Custom controls: buttons, icon buttons, segmented control, animated toggle, cards, text box, nav buttons.
- [ ] Themed dialogs: text input, confirm/info, shortcut capture, macro recorder, link app.
- [ ] Page transition animation.
- [ ] All five pages match the design boards in dark mode; light theme verified live.

---

## Issue 14 — Build a single self-contained exe, no admin

**Labels:** `build`, `packaging`

**Body**
Ship one exe that runs on Windows 11 x64 without installing .NET and without admin rights.

**Acceptance criteria**
- [ ] `dotnet publish ... -c Release -r win-x64 --self-contained true -o dist` produces `dist\MouseManagerPro.exe`.
- [ ] Single file, compressed, native libraries self-extracted, `asInvoker` manifest, Windows 11 supportedOS.
- [ ] App icon is embedded and generated by `tools/make-icon.ps1`.
- [ ] App launches and shows the window (verified by hand).

---

## Issue 15 — Unit tests and integration runner

**Labels:** `testing`

**Body**
Keep quality high with unit tests for pure logic and an integration runner for the real hook and send path.

**Acceptance criteria**
- [x] 100 unit tests cover key parsing, actions/validation, profiles, app matching, storage/import-export, macro recorder, localization parity and engine behaviour.
- [ ] Integration runner installs a real `WH_MOUSE_LL` hook, uses injected input with `processInjected: true` and F13–F16 keys, and writes `docs/test-results/integration-results.json`.
- [ ] 9/9 integration checks pass (hook install, held combo, disable, sequence, ReleaseAll, engine off, wheel, Raw Input status, stop/restart).
- [ ] Unit tests run in under 1 second and need no desktop session.

---

## Issue 16 — Documentation, dashboard and GitHub texts

**Labels:** `docs`

**Body**
Make the project easy to pick up and ship later.

**Acceptance criteria**
- [ ] README with banner, badges, feature table, architecture diagram, roadmap and honest test status.
- [ ] `docs/architecture.md`, `docs/parity-checklist.md`, `docs/manual-test-checklist.md`.
- [ ] GitHub issue and PR texts, push instructions.
- [ ] Static project dashboard in `dashboard/` (commits, features, tests, loop rounds, charts), ready for Vercel, not deployed.
- [ ] Loop logs in `docs/loops/`.
