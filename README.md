<p align="center">
  <img src="assets/banner.svg" alt="Mouse Manager Pro: map any mouse button to a key, a shortcut or a macro." width="100%">
</p>

<p align="center">
  <a href="#build-from-source"><img src="https://img.shields.io/badge/.NET-8-2b2b2e?style=flat-square" alt=".NET 8"></a>
  <img src="https://img.shields.io/badge/Windows-11-a84b09?style=flat-square" alt="Windows 11">
  <a href="#license"><img src="https://img.shields.io/badge/license-MIT-2b2b2e?style=flat-square" alt="MIT license"></a>
  <img src="https://img.shields.io/badge/unit%20tests-129%20passed-2e7d4f?style=flat-square" alt="129 unit tests passed">
  <img src="https://img.shields.io/badge/integration%20tests-9%2F9%20passed-2e7d4f?style=flat-square" alt="9 of 9 integration tests passed">
  <img src="https://img.shields.io/badge/exe-single%20file-2b2b2e?style=flat-square" alt="Single self-contained exe">
  <img src="https://img.shields.io/badge/UI-English%20%7C%20Deutsch-2b2b2e?style=flat-square" alt="English and German UI">
  <img src="https://img.shields.io/badge/admin%20rights-not%20needed-2b2b2e?style=flat-square" alt="No admin rights needed">
</p>

<p align="center">
  <a href="#what-it-does">What it does</a> -
  <a href="#interface">Interface</a> -
  <a href="#features">Features</a> -
  <a href="#architecture">Architecture</a> -
  <a href="#download-and-run">Download</a> -
  <a href="#quick-start">Quick start</a> -
  <a href="#build-from-source">Build</a> -
  <a href="#test-status">Test status</a> -
  <a href="#documentation">Docs</a> -
  <a href="https://mouse-manager-pro-dashboard.vercel.app">Dashboard</a>
</p>

---

## What it does

Mouse Manager Pro is a mouse button remapper for Windows 11. It maps the wheel click, both side buttons, extra gaming-mouse buttons, the scroll wheel and wheel tilt to a key, a combo such as `Ctrl+Shift+T`, a media key, a sequence of keys, or a macro with delays and repeat.

It is an independent reimplementation inspired by [Mouse Manager](https://github.com/RealityRipple/Mouse-Manager) (free, public domain) and the paid version, *Advanced Mouse Manager*. It keeps what the originals do and adds profiles, per-app switching, macros, wheel actions, a test page and a dark and light interface. It ships as one self-contained `.exe` and needs no administrator rights.

- **Engine:** low-level mouse hook (`WH_MOUSE_LL`) for buttons 3 to 5, wheel and tilt; Raw Input for buttons 6 and up; keys sent with `SendInput`.
- **Safety:** injected input is ignored, mapped presses are swallowed, and held keys are released on pause, disable and exit.
- **Interface:** WinUI 3 (Windows App SDK) in the official Windows 11 Fluent design: real Mica backdrop, NavigationView with Segoe Fluent Icons, Fluent controls and ContentDialogs, Segoe UI Variable, a muted sage green accent, light and dark themes, English and German, switched without a restart. See `DESIGN.md`.
- **Storage:** `%APPDATA%\Mouse Manager Pro\config.json`.

The mapping engine and the app are tested as listed in [Test status](#test-status). Physical side buttons and gaming-mouse buttons still need a check on your own mouse: see the [manual test checklist](docs/manual-test-checklist.md).

## Interface

The app looks like an official Microsoft Store Windows 11 app: real Mica material behind translucent cards, a standard title bar with caption buttons, a NavigationView left pane (Buttons, Profiles, Test, Settings, About, with Ctrl+1-5 and Alt+Left/Right), Fluent icons, one muted sage green accent, keycap chips for shortcuts, and ContentDialogs for prompts. Settings and About stay centred in tall windows. See `DESIGN.md` for the design record.

Screenshots of the app (WinUI 3 Mica UI):

| Page | Screenshot |
| --- | --- |
| Buttons | [docs/design/after/dark-buttons.png](docs/design/after/dark-buttons.png) |
| Profiles | [docs/design/after/dark-profiles.png](docs/design/after/dark-profiles.png) |
| Test | [docs/design/after/dark-test.png](docs/design/after/dark-test.png) |
| Settings | [docs/design/after/dark-settings.png](docs/design/after/dark-settings.png) |
| About | [docs/design/after/dark-about.png](docs/design/after/dark-about.png) |
| Action palette | [docs/design/after/dark-palette.png](docs/design/after/dark-palette.png) |
| Tray menu | [docs/design/after/tray-menu.png](docs/design/after/tray-menu.png) |

All screenshots were taken from the running app on 28 Dec 2026, in the dark theme with the sage green accent. The old WinForms screens are in `docs/design/before/` for comparison.

## Features

<p align="center"><img src="assets/features.svg" alt="Mouse Manager Pro feature table" width="100%"></p>

| # | Feature | Details |
| --- | --- | --- |
| 1 | **Button mapping** | Map button 3 (wheel click), 4 (X1), 5 (X2) and 6-20 (Raw Input) to one key, a combo (`Ctrl+Shift+T`), or a media key (play/pause, next, previous, volume, mute). **Hold** keeps the keys down while the button is held; **Tap** sends one tap per press. |
| 2 | **Disable a button** | The press is swallowed and nothing is sent. |
| 3 | **Profiles and JSON** | Add, rename, duplicate and delete profiles. One profile is the default. The profile list marks the default profile and the profile in use now. The default profile and the last profile cannot be deleted. Switch from the tray menu. Export and import profiles as JSON (bundles, single profiles and full configs are accepted on import). |
| 4 | **Per-app profiles** | Link a profile to one or more apps (for example `chrome.exe`). With auto mode on, the linked profile becomes active when that app is in front. Choosing a profile in the tray sets a temporary manual override until the app in front changes. |
| 5 | **Tray, startup, enable** | Runs in the tray with a right-click menu. **Start with Windows** uses the current user's `Run` key (no admin). The enable switch sits in the sidebar. |
| 6 | **Master hotkey and pause** | The Pause button in the sidebar pauses and resumes. It is disabled when the app is off, and the tray menu Pause item is disabled too. Global hotkey (default `Ctrl+Alt+M`) pauses and resumes. When the app is disabled, the hotkey enables it again. Pausing releases held keys. |
| 7 | **Macro editor and recorder** | Steps of keys, combos and pauses; move up or down, delete, repeat 1 to 100 times, record from the keyboard. |
| 8 | **Scroll wheel and tilt** | Wheel up, wheel down, tilt left and tilt right are buttons 30 to 33 and can be mapped like any other button. |
| 9 | **English and German, settings, about** | English and German UI with instant switch, a settings page, and an about page with version and engine info. |
| 10 | **Engine** | `WH_MOUSE_LL` and Raw Input on a dedicated STA thread. Mapped buttons are swallowed and the action is sent with `SendInput`. Injected input is ignored. Held state is tracked and `ReleaseAll()` releases keys and cancels tasks. |
| 11 | **Test page** | Live view of each mouse button pressed, whether it was handled or passed through, and the keys that were sent. It also works while paused or off and shows a banner. |
| 12 | **Build** | .NET 8 C# with WinUI 3 (Windows App SDK), one self-contained `win-x64` single-file exe at `dist\MouseManagerPro.exe` (v2.0.0), no admin. |
| 13 | **Fluent interface** | Real Mica backdrop, standard Windows 11 title bar, NavigationView with Fluent icons, sage green accent, light/dark/system theme, ContentDialog prompts, keycap hints. |

What Mouse Manager Pro adds over the originals: per-app profiles with manual override, macros and a recorder, scroll-wheel and tilt actions, Raw Input buttons 6 and up, dark and light custom UI, English and German, a live test page, JSON import and export, single-instance handling, and an error log.

### Button numbers

| Number | Button | Source |
| --- | --- | --- |
| `3` | Wheel click (middle button) | `WH_MOUSE_LL` |
| `4` | Back button (X1) | `WH_MOUSE_LL` |
| `5` | Forward button (X2) | `WH_MOUSE_LL` |
| `6`-`20` | Extra gaming-mouse buttons | Raw Input and HID usages (cannot be swallowed, passed through) |
| `30` / `31` | Scroll wheel up / down | `WH_MOUSE_LL` |
| `32` / `33` | Wheel tilt left / right | `WH_MOUSE_LL` |

### Action modes

| Mode | Behaviour |
| --- | --- |
| **Pass through** | The button keeps its normal Windows function. This is the default for unmapped buttons. |
| **Shortcut** | One key, a combo or a media key. **Hold**: keys go down on press and up on release. **Tap**: one tap per press. |
| **Sequence** | Keys and combos typed one after another, with optional pauses (0 to 600 000 ms). |
| **Macro** | Like a sequence. It can repeat (1 to 100 times) and can be recorded from the keyboard. |
| **Disable** | Swallow the button and send nothing. |

Mapped actions are validated before they are saved (key combos, delays, repeat range).

## Architecture

<p align="center"><img src="assets/architecture.svg" alt="Mouse Manager Pro architecture diagram" width="100%"></p>

A button press travels like this:

1. **HookHost** (dedicated STA thread, message-only window) receives the mouse event from `WH_MOUSE_LL`, or an extra button from Raw Input (`HidP_GetUsages`).
2. Injected input (`LLMHF_INJECTED`) is ignored. The test runner can opt in with the `processInjected` flag.
3. **HookHost** calls **MouseMasterEngine.ProcessButton**. The engine reads the current profile for the button, decides whether to swallow the event, and sends keys through **IInputSender**.
4. **SendInputKeySender** sends the keys with `SendInput`: modifiers first, released in reverse.
5. **AppController** owns the engine, the hook host, the foreground watcher, the master hotkey and persistence. **ProfileResolver** picks the profile: enabled, auto mode, manual override, app linked to the foreground process, selected profile. The UI receives controller events on the UI thread.

More detail, including threading and safety rules: [docs/architecture.md](docs/architecture.md).

## Roadmap

<p align="center"><img src="assets/roadmap.svg" alt="Mouse Manager Pro roadmap" width="100%"></p>

## Download and run

The build output is a single self-contained executable:

```
dist\MouseManagerPro.exe
```

- Windows 11, 64-bit. No .NET install and no admin rights needed.
- Size: about 69 MB (the .NET 8 runtime is bundled and compressed).
- The first start shows the window. Closing the window keeps the app running in the tray. Use **Exit** in the tray menu to quit.
- Configuration: `%APPDATA%\Mouse Manager Pro\config.json`
- Unexpected errors are written to `%APPDATA%\Mouse Manager Pro\error.log`

A second start of `MouseManagerPro.exe` does not open a second copy. It asks the running copy to show its window.

## Quick start

1. Start `dist\MouseManagerPro.exe`. The app opens on the **Buttons** page with the **Default** profile.
2. Pick a button in the left list (for example **Back button (X1)**).
3. On the right choose **Shortcut**, click **Record shortcut**, and press the keys you want (for example `Ctrl+Shift+T`). Choose **Hold** or **Tap**. Click **Apply**.
4. Press that mouse button in any app. The shortcut is sent instead of the original button.
5. Open **Test** to see which button was pressed, whether it was handled, and which keys were sent.
6. Open **Profiles** to add a profile, link it to an app (`chrome.exe`), and let **Switch profiles by app** switch automatically.
7. Use the tray icon to switch profiles, pause or resume, open the window or exit. Press `Ctrl+Alt+M` anywhere to pause or resume. `Ctrl+1` to `Ctrl+5` switch pages.

See [QUICKSTART.md](QUICKSTART.md) for the three-step version.

## Build from source

Requirements: Windows 11 and the .NET SDK (target framework `net8.0-windows10.0.22000.0`; built with SDK 10.0.401). The test projects set `RollForward=Major`, so they also run on newer runtimes.

```powershell
# 1. Build the app (WinUI 3 needs Platform=x64)
dotnet build src/MouseMaster.App/MouseMaster.App.csproj -p:Platform=x64

# 2. Unit tests (129 tests)
dotnet test tests/MouseMaster.Tests/MouseMaster.Tests.csproj

# 3. Integration runner: real WH_MOUSE_LL hook and SendInput path (9 checks, injected input, F13-F16 keys)
dotnet run --project tests/MouseMaster.IntegrationTests/MouseMaster.IntegrationTests.csproj -- --json docs/test-results/integration-results.json

# 4. Publish the single self-contained exe to dist\
dotnet publish src/MouseMaster.App/MouseMaster.App.csproj -c Release -p:Platform=x64 -r win-x64 --self-contained true -o dist
```

The integration runner needs an interactive desktop session because it installs a real low-level mouse hook and injects test events. It writes its results to `docs/test-results/integration-results.json`. The app icon is generated by `tools/make-icon.ps1` (multi-size `.ico`).

## Test status

### What was tested and passed

| Check | Result | How |
| --- | --- | --- |
| Unit tests: keys, actions, profiles, app matching, storage, import/export, macro recorder, localization parity, engine | **129 / 129 pass** | `dotnet test tests/MouseMaster.Tests` (20 runs in a row after the #11 engine test fix) |
| Integration runner (real hook and send path) | **9 / 9 pass** | `tests/MouseMaster.IntegrationTests`, results in [`docs/test-results/integration-results.json`](docs/test-results/integration-results.json) |
| Hook installs, Raw Input registers, hook stops and restarts | pass | integration runner |
| Held combo: keys down on press, up on release | pass | integration runner (injected, `processInjected`) |
| Disabled button swallowed, nothing sent | pass | integration runner |
| Sequence taps keys in order | pass | integration runner |
| `ReleaseAll` releases held keys (no stuck keys) | pass | integration runner |
| Engine off: passes through, sends nothing | pass | integration runner |
| Wheel notch triggers a mapped sequence | pass | integration runner |
| App window, all 5 pages open and render | pass | by hand in the running app and screenshots in `docs/design/after/`, 28 Dec 2026 |
| Light theme switch | pass | by hand (live switch in Settings) |
| Language switch English to German | pass | by hand (whole UI switched live) |
| Settings saved to `%APPDATA%\Mouse Manager Pro\config.json` | pass | by hand (file inspected) |
| Test page live events | pass | real wheel-up and wheel-down events shown as "Passed through" while unmapped |
| Single self-contained exe built and launched | pass | `dist\MouseManagerPro.exe` (about 100 MB, WinUI 3 self-contained) |
| Tray menu and Exit | pass | opened from the running app, screenshot in `docs/design/after/tray-menu.png` |

Integration results note: Raw Input registered with 1 HID device. **0 raw button events** were observed, because the test runner only injects standard mouse input (wheel and buttons 4/5 paths), not HID raw reports.

### What still needs a real mouse (not verified end to end)

- Physical **X1/X2** side buttons mapped to a shortcut in a third-party app.
- Physical **extra buttons 6+** on a gaming mouse through Raw Input.
- **Tilt wheel** left and right.
- **Macro recorder dialog** with a real keyboard (the recorder logic is unit tested; the dialog was checked in the UI only).
- **Tray menu profile switch and pause/resume** (the menu and Exit were checked).
- **Start with Windows** toggle effect after sign-in.
- **Master hotkey** `Ctrl+Alt+M` pause/resume in another app.
- **Single-instance re-show** (second launch brings the window back).
- **Elevated windows** (a non-elevated hook cannot send input to an admin window; Windows blocks it).
- **Hook drop recovery** (Windows silently removing the hook; the app retries on show or resume).

Use the [manual test checklist](docs/manual-test-checklist.md) to cover these items with your mouse.

## Project structure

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
│  └─ MouseMaster.App/             # WinUI 3 UI (Windows App SDK, net8.0-windows10.0.22000.0, single exe)
│     ├─ App.xaml, App.xaml.cs     # WinUI application entry
│     ├─ MainWindow.xaml(.cs)      # Mica window, title bar, NavigationView, pages host, screenshot hook
│     ├─ FluentUi.cs               # Fluent tokens, keycaps, page base
│     ├─ ButtonsPage.cs            # Button list and action editor
│     ├─ ProfilesPage.cs           # Profiles, app links, import/export
│     ├─ TestPage.cs               # Live readout and event log
│     ├─ SettingsPage.cs           # Theme, language, startup, hotkey, data
│     ├─ AboutPage.cs              # Brand, links, features, facts
│     ├─ Dialogs.cs                # ContentDialogs and the "/" action palette
│     ├─ AppController.cs          # Profiles, engine, hotkey, hook retry, persistence, events
│     ├─ TrayService.cs            # Tray icon and menu
│     ├─ StartupManager.cs         # Per-user Run key
│     ├─ AppLog.cs                 # error.log writer
│     ├─ Program.cs                # Single instance and WinUI start
│     └─ Assets/mousemaster.ico, Assets/appicon.png
├─ tests/
│  ├─ MouseMaster.Tests/           # 129 unit tests
│  └─ MouseMaster.IntegrationTests/# Real hook and SendInput runner
├─ tools/make-icon.ps1             # Generates the multi-size app icon
├─ docs/                           # Architecture, parity, manual checklist, GitHub texts, loops, test results, design
├─ assets/                         # README SVG diagrams (banner, architecture, features, roadmap)
├─ dashboard/                      # Static project dashboard (deploy to Vercel later)
├─ dist/                           # Build output (gitignored): MouseManagerPro.exe
├─ DESIGN.md                       # Bench design tokens and rules
├─ QUICKSTART.md
├─ LICENSE
└─ README.md
```

## Documentation

- [DESIGN.md](DESIGN.md): Mica UI / Fluent design record (stack, material, navigation, pages, tokens)
- [docs/architecture.md](docs/architecture.md): components, button-press flow, threading, safety, storage, localization, UI
- [docs/parity-checklist.md](docs/parity-checklist.md): Mouse Manager and Advanced Mouse Manager feature comparison and status
- [docs/manual-test-checklist.md](docs/manual-test-checklist.md): real-mouse test plan with expected results
- [docs/github/ISSUES.md](docs/github/ISSUES.md): GitHub issue texts, one per feature
- [docs/github/PULL_REQUESTS.md](docs/github/PULL_REQUESTS.md): PR texts matching the local branches
- [docs/github/PUSH.md](docs/github/PUSH.md): steps to push and open issues and PRs
- [docs/loops/README.md](docs/loops/README.md): Ralph loop and Gauntlet loop, with logs in `docs/loops/ralph-log.md` and `docs/loops/gauntlet-log.md`
- [docs/test-results/integration-results.json](docs/test-results/integration-results.json): machine-readable integration run
- [Dashboard](https://mouse-manager-pro-dashboard.vercel.app): live project dashboard with commits, features, tests and loop rounds. Source in [dashboard/](dashboard/).

## Skills used

Skills cloned into `.agents/skills/` (gitignored) and followed while building:

- **grill-me**: one short round of questions at the start; the rest decided and recorded.
- **reverse-engineer-anything** (with self-learning loop): studied the original Mouse Manager source and the public notes on the paid app; wrote new code, copied nothing from the paid app.
- **ralph-wiggum-loop** (the `ralph-loop` skill from opencue/skills): same goal prompt round after round, reading files and git history from the last round, until `DONE`.
- **gauntlet-loop**: a builder makes the artifact; a fresh critic compares it with the bar and names the single biggest gap; the builder fixes it.
- **impeccable**, **frontend-design**, **canvas-design**, **theme-factory**, **design-an-interface**: redesign of the app, brand and dashboard (Bench identity).
- **Freebuff design style packs**: the data-dense pack as a starting point for the screens.

## Credits

- Inspired by [Mouse Manager](https://github.com/RealityRipple/Mouse-Manager) by Andrew Sachen (public domain / Unlicense) and its paid sibling **Advanced Mouse Manager**. Mouse Manager Pro is an independent reimplementation with a new engine and new code; no code from the paid app was used.
- Design: Freebuff design artifact *Mouse Manager Pro - Bench identity*.

## License

MIT. Free and open source. See [LICENSE](LICENSE).
