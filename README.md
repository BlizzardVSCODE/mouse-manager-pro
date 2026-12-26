<p align="center">
  <img src="assets/banner.svg" alt="Mouse Manager Pro — Every mouse button, exactly your way." width="100%">
</p>

<p align="center">
  <a href="#build-from-source"><img src="https://img.shields.io/badge/.NET-8-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt=".NET 8"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?style=flat-square&logo=windows11&logoColor=white" alt="Windows 11">
  <a href="#license"><img src="https://img.shields.io/badge/license-MIT-3DDC97?style=flat-square" alt="MIT license"></a>
  <img src="https://img.shields.io/badge/unit%20tests-100%20passed-3DDC97?style=flat-square" alt="100 unit tests passed">
  <img src="https://img.shields.io/badge/integration%20tests-9%2F9%20passed-4C8DFF?style=flat-square" alt="9 of 9 integration tests passed">
  <img src="https://img.shields.io/badge/single%20exe-self--contained-4C8DFF?style=flat-square" alt="Single self-contained exe">
  <img src="https://img.shields.io/badge/UI-English%20%7C%20Deutsch-F5A524?style=flat-square" alt="English and German UI">
  <img src="https://img.shields.io/badge/admin%20rights-not%20required-8C9AB5?style=flat-square" alt="No admin rights needed">
</p>

<p align="center">
  <a href="#-what-it-does">What it does</a> ·
  <a href="#-features">Features</a> ·
  <a href="#-architecture">Architecture</a> ·
  <a href="#-download-and-run">Download</a> ·
  <a href="#-quick-start">Quick start</a> ·
  <a href="#build-from-source">Build</a> ·
  <a href="#-test-status">Test status</a> ·
  <a href="#-documentation">Docs</a> ·
  <a href="dashboard/">Dashboard</a>
</p>

---

## ✨ What it does

**Mouse Manager Pro** is a free, open-source mouse button remapper for Windows 11. It maps the wheel click, both side buttons, extra gaming-mouse buttons, the scroll wheel and wheel tilt to **any keyboard shortcut** — a single key, a combo such as `Ctrl+Shift+T`, media keys, a sequence of keys, or a macro with delays and repeat.

It is an independent reimplementation inspired by [Mouse Manager](https://github.com/RealityRipple/Mouse-Manager) (free, public domain) and its paid sibling *Advanced Mouse Manager*: it keeps what the originals do, adds profiles, per-app auto switching, macros, scroll-wheel actions, a test page and a modern dark/light UI, and ships as **one self-contained `.exe`** that needs **no administrator rights**.

- **Engine:** global low-level mouse hook (`WH_MOUSE_LL`) + Raw Input for buttons 6+, keys sent with `SendInput`.
- **Safety:** injected input is ignored, mapped presses are swallowed, and held keys are always released — no stuck keys.
- **UI:** custom-drawn WinForms — no default Windows look. Dark and light themes, English and German, instant switching.
- **Storage:** `%APPDATA%\Mouse Manager Pro\config.json`.

> **Honest state:** the mapping engine and the app were built and tested as described in [Test status](#-test-status). Physical side buttons and gaming-mouse buttons still need a check on your own mouse: see the [manual test checklist](docs/manual-test-checklist.md).

## 🖼 Screens and design

Every screen was designed first in Freebuff design (boards, tokens, 6 artboards), then implemented to match.

**Design artifact:** [Mouse Manager Pro — App Screens](/#artifact=01a2b3d5-5e05-70e2-b1cd-4d4c0fc2e716) (revision 4)

| Board | Content |
| --- | --- |
| `b-buttons` | Dark **Buttons** page: button list on the left, action editor (Shortcut / Sequence / Macro / Disable) on the right |
| `b-profiles` | Dark **Profiles** page: profile cards, auto-switch toggle, linked apps, import/export |
| `b-test` | Dark **Test** page: live button tiles, keys-sent card, recent events list |
| `b-settings` | Dark **Settings** page: appearance, behaviour, master hotkey, data folder |
| `b-about` | Dark **About** page: logo, version pill, feature list, engine and license info |
| `b-buttons-light` | Light theme variant of the Buttons page |

The README does not include fake screenshots. The images above the fold are hand-written SVG diagrams of the real feature set and architecture; the app itself is the source of truth for its look.

## 🧩 Features

<p align="center"><img src="assets/features.svg" alt="Mouse Manager Pro feature table" width="100%"></p>

| # | Feature | Details |
| --- | --- | --- |
| 1 | **Button mapping** | Map button 3 (wheel click), 4 (X1), 5 (X2) and 6–20 (Raw Input) to a single key, a combo (`Ctrl+Shift+T`), or media keys (play/pause, next, previous, volume, mute). Choose **hold** (keys stay down while the button is held) or **tap** (one tap per press). |
| 2 | **Disable a button** | The press is swallowed and nothing is sent. |
| 3 | **Profiles + JSON** | Add, rename, duplicate, delete. One active profile. Switch from the tray menu. Import and export profiles as JSON (bundles, single profiles and full configs are accepted on import). |
| 4 | **Per-app profiles** | Link a profile to one or more apps (for example `chrome.exe`). With **auto mode** on, the linked profile becomes active when that app is in front. Choosing a profile in the tray is a temporary **manual override** until the app in front changes. |
| 5 | **Tray, startup, enable** | Runs quietly in the tray with a right-click menu. **Start with Windows** uses the current user's `Run` key (no admin). Master **enable** switch. |
| 6 | **Master hotkey + pause** | Global hotkey (default `Ctrl+Alt+M`) pauses and resumes. When the app is disabled, the hotkey re-enables it. Pausing releases held keys. |
| 7 | **Macro editor + recorder** | Steps of keys, combos and pauses, reorder with up/down, delete, repeat 1–100, record from the keyboard. |
| 8 | **Scroll wheel + tilt** | Wheel up, wheel down, tilt left and tilt right are extra buttons (30–33) and can be mapped like any other button. |
| 9 | **EN + DE, settings, about** | English and German UI (instant switch), settings page, about page with version and engine info. |
| 10 | **Engine** | `WH_MOUSE_LL` + Raw Input on a dedicated STA thread; mapped buttons are swallowed and the action is sent with `SendInput`; injected input is ignored; held state is tracked and `ReleaseAll()` releases keys and cancels tasks. |
| 11 | **Test page** | Live view of each mouse button pressed, whether it was handled or passed through, and the keys that were sent — works while paused too. |
| 12 | **Build** | .NET 8 C# (WinForms), single self-contained `win-x64` exe in `dist\MouseManagerPro.exe`, no admin. |

**Bonus beyond the originals:** per-app profiles with manual override, macros and a recorder, scroll-wheel and tilt actions, raw HID buttons 6+, dark/light custom UI, English/German, live test page, JSON import/export, single-instance handling, error log.

### Button numbers

| Number | Button | Source |
| --- | --- | --- |
| `3` | Wheel click (middle button) | `WH_MOUSE_LL` |
| `4` | Back button (X1) | `WH_MOUSE_LL` |
| `5` | Forward button (X2) | `WH_MOUSE_LL` |
| `6`–`20` | Extra gaming-mouse buttons | Raw Input + HID usages (cannot be swallowed, passed through) |
| `30` / `31` | Scroll wheel up / down | `WH_MOUSE_LL` |
| `32` / `33` | Wheel tilt left / right | `WH_MOUSE_LL` |

### Action modes

| Mode | Behaviour |
| --- | --- |
| **Pass through** | The button keeps its normal Windows function (default for unmapped buttons). |
| **Shortcut** | One key, a combo or a media key. **Hold** = keys go down on press and up on release. **Tap** = one tap per press. |
| **Sequence** | Keys and combos typed one after another, with optional pauses (0–600 000 ms). |
| **Macro** | Like a sequence, and it can repeat (1–100 times) and be recorded from the keyboard. |
| **Disable** | Swallow the button and send nothing. |

Mapped actions are validated before they are saved (key combos, delays, repeat range).

## 🏗 Architecture

<p align="center"><img src="assets/architecture.svg" alt="Mouse Manager Pro architecture diagram" width="100%"></p>

A button press travels like this:

1. **HookHost** (dedicated STA thread, message-only window) receives the mouse event from `WH_MOUSE_LL`, or an extra button from `Raw Input` (`HidP_GetUsages`).
2. Injected input (`LLMHF_INJECTED`) is ignored. For tests the runner can opt in with the `processInjected` flag.
3. **HookHost** asks **MouseMasterEngine.ProcessButton**: the engine reads the current profile for the button, decides whether to swallow the event, and sends keys through **IInputSender**.
4. **SendInputKeySender** sends the keys with `SendInput` (modifiers first, released in reverse).
5. **AppController** owns the engine, the hook host, the foreground watcher, the master hotkey and persistence. **ProfileResolver** picks the profile: enabled → auto mode → manual override → app linked to the foreground process → selected profile. The UI listens to controller events on the UI thread.

More detail, including threading and safety rules: **[docs/architecture.md](docs/architecture.md)**.

## 🗺 Roadmap

<p align="center"><img src="assets/roadmap.svg" alt="Mouse Manager Pro roadmap" width="100%"></p>

## 📥 Download and run

The build output is a single self-contained executable:

```
dist\MouseManagerPro.exe
```

- Windows 11, 64-bit. No .NET install needed, no admin rights needed.
- Size: about 66 MB (the .NET 8 runtime is bundled and compressed).
- First start shows the window; closing the window keeps the app running in the tray. Use **Exit** in the tray menu to quit.
- Configuration: `%APPDATA%\Mouse Manager Pro\config.json`
- Unexpected errors are logged to: `%APPDATA%\Mouse Manager Pro\error.log`

> A second start of `MouseManagerPro.exe` does not open a second copy; it asks the running copy to show its window.

## 🚀 Quick start

1. Start `dist\MouseManagerPro.exe`. The app opens on the **Buttons** page with the **Default** profile.
2. Pick a button in the left list (for example **Back button (X1)** = 4).
3. On the right choose **Shortcut**, click **Record shortcut** and press the keys you want (for example `Ctrl+Shift+T`). Choose **Hold** or **Tap**. Click **Apply**.
4. Press that mouse button in any app. The shortcut is sent instead of the original button.
5. Open **Test** to see live which button was pressed, whether it was handled, and which keys were sent.
6. Open **Profiles** to add a profile, link it to an app (`chrome.exe`) and let **Switch profiles by app** do the work automatically.
7. Use the tray icon to switch profiles, pause/resume, open the window or exit. Press `Ctrl+Alt+M` anywhere to pause or resume.

## 🔨 Build from source

Requirements: Windows 11 with the .NET SDK (the project targets `net8.0-windows`; it was built with SDK 10.0.401). The test projects set `RollForward=Major` so they also run on newer runtimes.

```powershell
# 1. Build the app
dotnet build src/MouseMaster.App/MouseMaster.App.csproj

# 2. Unit tests (100 tests)
dotnet test tests/MouseMaster.Tests/MouseMaster.Tests.csproj

# 3. Integration runner: real WH_MOUSE_LL hook + SendInput path (9 checks, injected input, F13–F16 keys)
dotnet run --project tests/MouseMaster.IntegrationTests/MouseMaster.IntegrationTests.csproj -- --json docs/test-results/integration-results.json

# 4. Publish the single self-contained exe to dist\
dotnet publish src/MouseMaster.App/MouseMaster.App.csproj -c Release -r win-x64 --self-contained true -o dist
```

The integration runner needs an interactive desktop session because it installs a real low-level mouse hook and injects test events. It writes its results to `docs/test-results/integration-results.json`. The app icon is generated by `tools/make-icon.ps1` (multi-size `.ico`).

## ✅ Test status

### What was tested and passed

| Check | Result | How |
| --- | --- | --- |
| Unit tests: keys, actions, profiles, app matching, storage, import/export, macro recorder, localization parity, engine | **100 / 100 pass** | `dotnet test tests/MouseMaster.Tests` |
| Integration runner (real hook + send path) | **9 / 9 pass** | `tests/MouseMaster.IntegrationTests`, results in [`docs/test-results/integration-results.json`](docs/test-results/integration-results.json) |
| Hook installs, Raw Input registers, hook stops and restarts | pass | integration runner |
| Held combo: keys down on press, up on release | pass | integration runner (injected, `processInjected`) |
| Disabled button swallowed, nothing sent | pass | integration runner |
| Sequence taps keys in order | pass | integration runner |
| `ReleaseAll` releases held keys (no stuck keys) | pass | integration runner |
| Engine off: passes through, sends nothing | pass | integration runner |
| Wheel notch triggers a mapped sequence | pass | integration runner |
| App window, all 5 pages render in dark theme | pass | by hand, 26 Dec 2026 |
| Light theme switch | pass | by hand (live switch in Settings) |
| Language switch English → German | pass | by hand (whole UI switched live) |
| Settings saved to `%APPDATA%\Mouse Manager Pro\config.json` | pass | by hand (file inspected) |
| Test page live events | pass | real wheel-up/down events shown as "Passed through" while unmapped |
| Single self-contained exe built and launched | pass | `dist\MouseManagerPro.exe` (~66 MB) |
| Tray icon created | seen | by hand (menu not clicked in testing) |

Integration results note: Raw Input registered with 1 HID device; **0 raw button events** were observed, because the test runner only injects standard mouse input (wheel and buttons 4/5 paths), not HID raw reports.

### What still needs a real mouse (not verified end-to-end)

- Physical **X1/X2** side buttons mapped to a shortcut in a third-party app.
- Physical **extra buttons 6+** on a gaming mouse through Raw Input.
- **Tilt wheel** left/right.
- **Macro recorder dialog** with a real keyboard (the recorder logic is unit tested; the dialog was checked in the UI only).
- **Tray menu** clicks (switch profile, pause/resume, exit).
- **Start with Windows** toggle effect after sign-in.
- **Master hotkey** `Ctrl+Alt+M` pause/resume in another app.
- **Single-instance re-show** (second launch brings the window back).
- **Elevated windows** (a non-elevated hook cannot send input to an admin window; Windows blocks it).
- **Hook drop recovery** (Windows silently removing the hook; the app retries on show/resume).

Use the **[manual test checklist](docs/manual-test-checklist.md)** to cover these items with your mouse.

## 📁 Project structure

```
Mouse Manager Pro/
├─ src/
│  ├─ MouseMaster.Core/            # No UI, fully unit tested
│  │  ├─ Models/                   # ButtonCatalog, Actions, Profile, AppConfig
│  │  ├─ Keys/                     # KeyCombo, KeyCatalog, InputSender (SendInput)
│  │  ├─ Interop/                  # NativeMethods, ForegroundApp
│  │  ├─ AppMatching/              # AppMatcher, ProfileResolver
│  │  ├─ Storage/                  # ConfigStore, ProfileTransfer (JSON import/export)
│  │  ├─ Macros/                   # MacroRecorder
│  │  ├─ Engine/                   # MouseMasterEngine, HookHost, KeyboardCaptureService
│  │  └─ Localization/             # L (English + German strings)
│  └─ MouseMaster.App/             # WinForms UI (net8.0-windows, single exe)
│     ├─ Theme.cs, Controls.cs     # Palette, fonts, custom-drawn controls
│     ├─ Dialogs.cs                # Text input, confirm, shortcut capture, macro record, link app
│     ├─ AppController.cs          # Profiles, engine, hotkey, hook retry, persistence, events
│     ├─ TrayService.cs            # Tray icon and menu
│     ├─ StartupManager.cs         # Per-user Run key
│     ├─ AppLog.cs                 # error.log writer
│     ├─ MainForm.cs, Program.cs   # Shell, navigation, single instance
│     ├─ Pages/                    # Mapping, Profiles, Test, Settings, About
│     └─ assets/mousemaster.ico
├─ tests/
│  ├─ MouseMaster.Tests/           # 100 unit tests
│  └─ MouseMaster.IntegrationTests/# Real hook + SendInput runner
├─ tools/make-icon.ps1             # Generates the multi-size app icon
├─ docs/                           # Architecture, parity, manual checklist, GitHub texts, loops, test results
├─ assets/                         # README SVG diagrams (banner, architecture, features, roadmap)
├─ dashboard/                      # Static project dashboard (deploy to Vercel later)
├─ dist/                           # Build output (gitignored): MouseManagerPro.exe
├─ LICENSE
└─ README.md
```

## 📚 Documentation

- [docs/architecture.md](docs/architecture.md) — components, button-press flow, threading, safety, storage, localization
- [docs/parity-checklist.md](docs/parity-checklist.md) — Mouse Manager + Advanced Mouse Manager feature comparison and status
- [docs/manual-test-checklist.md](docs/manual-test-checklist.md) — real-mouse test plan with expected results
- [docs/github/ISSUES.md](docs/github/ISSUES.md) — ready-to-create GitHub issue texts (one per feature)
- [docs/github/PULL_REQUESTS.md](docs/github/PULL_REQUESTS.md) — PR texts matching the local feature branches
- [docs/github/PUSH.md](docs/github/PUSH.md) — exact commands to create the public repo, push and open issues/PRs once `gh` is logged in
- [docs/loops/README.md](docs/loops/README.md) — Ralph loop + Gauntlet loop, with the logs in `docs/loops/ralph-log.md` and `docs/loops/gauntlet-log.md`
- [docs/test-results/integration-results.json](docs/test-results/integration-results.json) — machine-readable integration run
- [dashboard/](dashboard/) — project dashboard: commits, features, tests, loop rounds, charts

## 🤖 Skills and loops used

Skills cloned into `.agents/skills/` (gitignored) and followed while building:

- **grill-me** — one short round of questions at the start; the rest decided and recorded.
- **reverse-engineer-anything** (+ self-learning loop) — studied the original Mouse Manager source and the public notes on the paid app; wrote clean new code, copied nothing from the paid app.
- **ralph-wiggum-loop** (the `ralph-loop` skill from opencue/skills) — same goal prompt round after round, reading files and git history from the last round, until `DONE`.
- **gauntlet-loop** — a builder makes the real artifact; a fresh critic that never sees the builder's reasoning compares it with the bar and names the single biggest gap; the builder fixes it.
- **frontend-design** (anthropics/skills) — design quality of the Freebuff design boards and the UI.

Loop logs: [docs/loops/ralph-log.md](docs/loops/ralph-log.md) and [docs/loops/gauntlet-log.md](docs/loops/gauntlet-log.md).

## 🙏 Credits

- Inspired by **[Mouse Manager](https://github.com/RealityRipple/Mouse-Manager)** by Andrew Sachen (public domain / Unlicense) and its paid sibling **Advanced Mouse Manager**. Mouse Manager Pro is an independent reimplementation with a new engine and new code; no code from the paid app was used.
- UI design and tokens: Freebuff design artifact *Mouse Manager Pro — App Screens*.

## 📄 License

MIT — free and open source. See [LICENSE](LICENSE).
