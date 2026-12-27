# GitHub pull requests (texts)

Every PR was merged locally on `main` with a merge commit (`--no-ff`, message `Merge PR #n: ...`), because the PC has no GitHub sign-in for git. The remote is `https://github.com/BlizzardVSCODE/mouse-manager-pro.git` (public, empty at first). See [PUSH.md](PUSH.md) for the push steps and the exact error.

| PR | Branch | Merge commit on `main` | Status |
| --- | --- | --- | --- |
| #1 | `feature/core-engine` | core library, engine, tests and solution skeleton | merged locally |
| #2 | `feature/integration-tests` | `3bc39ad` Merge PR #2: integration tests for hook and send path | merged locally |
| #3 | `feature/app-ui` | `f431465` Merge PR #3: app UI (theme kit, pages, shell, tray and controller) | merged locally |
| #4 | `feature/gauntlet-fixes` | `15c47e5` Merge PR #4: Gauntlet round fixes | merged locally |
| #5 | `feature/docs-dashboard` | `e708e76` Merge PR #5: docs, README, SVG stats, loop logs and dashboard | merged locally |
| #6 | `feature/rename-and-win11` | rename to Mouse Manager Pro, Windows 11 only, quickstart, new exe name | merged locally |
| #7 | `design-system` | Bench palette, type scale, controls, sidebar and brand mark | open, not merged |
| #8 | `buttons-page` | Buttons page layout | open, not merged |
| #9 | `profiles-page` | Profiles page layout | open, not merged |
| #10 | `test-page` | Test page layout | open, not merged |
| #11 | `settings-about` | Settings and About pages | open, not merged |
| #12 | `tray-and-dialogs` | Tray menu and dialogs | open, not merged |
| #13 | `brand-and-icons` | App icon and brand mark | open, not merged |
| #14 | `readme-docs` | README, quickstart, docs and GitHub texts | open, not merged |
| #15 | `dashboard` | Project dashboard in the Bench design | open, not merged |
| #16 | `accessibility` | Contrast, focus, tab order and screen reader notes | open, not merged |

> Note: because the feature branches are already merged into `main`, GitHub cannot open a non-empty PR from them after `main` is pushed. Use these texts as the record of what was reviewed and merged; for new work, push a branch first and open the PR before merging.

---

## PR #1 - Core library, mapping engine and unit tests

**Branch:** `feature/core-engine` → `main`

**Summary**
Adds the complete UI-free core: button catalog, actions and validation, profiles and app config, key combo parsing and catalog, Win32 interop, app matching and profile resolution, JSON storage and import/export, macro recorder, the mapping engine, the `WH_MOUSE_LL` + Raw Input hook host, the keyboard capture service and English/German localization.

**Commits**
- `b39110f` feat(core): add button catalog, button actions and profile/app config models
- `9eb1697` feat(keys): add key-combo parser, key catalog and SendInput key sender
- `624c683` feat(core): add Win32 interop, foreground app watcher and en/de translations
- `c240a0f` feat(core): add app matching, profile resolver, JSON storage, import/export and macro recorder
- `13f4536` feat(engine): add mapping engine, low-level mouse hook host, raw input parser and key capture hook
- `2d97a99` test: add 98 unit tests for keys, actions, profiles, app matching, storage, macros and engine
- `a071d55` chore: checkpoint core library
- `2a2a3c5` chore: add solution skeleton, build props and project files

**Test plan**
- [x] `dotnet build src/MouseMaster.Core/MouseMaster.Core.csproj`
- [x] `dotnet test tests/MouseMaster.Tests/MouseMaster.Tests.csproj` → 100/100 pass
- [x] Localization test confirms EN and DE have the same keys and placeholder counts

---

## PR #2 - Integration runner for the real hook and send path

**Branch:** `feature/integration-tests` → `main` (merge `3bc39ad`)

**Summary**
Adds `tests/MouseMaster.IntegrationTests`, a console runner that installs a real `WH_MOUSE_LL` hook plus Raw Input, injects mouse input with the `processInjected` test flag and checks what the engine sends using F13-F16 keys. Results are written to `docs/test-results/integration-results.json`.

**Checks**
1. Hook host installs `WH_MOUSE_LL` and registers Raw Input (1 HID device)
2. Held combo: keys down on press, up in reverse on release (`Ctrl+Alt+F9`)
3. Disabled button is swallowed and sends nothing
4. Sequence taps keys in order (`F13 → F14 → F15`)
5. `ReleaseAll` releases held keys once (no stuck keys)
6. Engine off: passes through and sends nothing
7. Wheel notch triggers a mapped sequence (`F16`)
8. Raw Input registration status (registered, 1 HID device, 0 raw button events observed)
9. Hook host stop and restart

**Test plan**
- [x] `dotnet run --project tests/MouseMaster.IntegrationTests/MouseMaster.IntegrationTests.csproj -- --json docs/test-results/integration-results.json` → 9/9 pass on Windows 11 (build 10.0.26300)

**Known limits**
- The runner does not produce HID raw button reports; buttons 6+ need a real gaming mouse (manual checklist section 3).
- It needs an interactive desktop session and temporarily installs a global mouse hook while it runs.

---

## PR #3 - App UI: theme kit, pages, shell, tray and controller

**Branch:** `feature/app-ui` → `main` (merge `f431465`)

**Summary**
Implements the WinForms app in the Bench design: dark and light palette, custom-drawn controls with hover, press and focus states, themed dialogs, the borderless main window with sidebar and animated page switching, the five pages (Buttons, Profiles, Test, Settings, About), the application controller (profiles, hotkey, hook retry, persistence, events), tray icon and menu, Start-with-Windows manager, single-instance handling and the error log.

**Commits**
- `de6544d` feat(ui): add dark/light theme kit, custom controls, dialogs and app icon
- `e0d5079` feat(app): add application controller, tray service, startup manager and error log
- `05ef056` feat(ui): add the five pages (buttons, profiles, test, settings, about)
- `e93d592` feat(ui): add borderless main window shell with sidebar, tray, single instance and slide transitions
- `d649dd5` feat(l10n): add UI strings for pages, tiles and section headers (EN + DE)

**Test plan**
- [x] `dotnet build src/MouseMaster.App/MouseMaster.App.csproj` → succeeds
- [x] `dotnet publish ... -o dist` → `dist\MouseManagerPro.exe` (~69 MB, self-contained)
- [x] Launch app: window opens, all five pages render in dark theme
- [x] Switch to light theme live (Settings) - full repaint
- [x] Switch to German live (Settings) - all pages, sidebar and buttons translated
- [x] Settings persisted to `%APPDATA%\Mouse Manager Pro\config.json`
- [x] Test page shows real wheel-up/down events as "Passed through" while unmapped
- [ ] Real-mouse checks listed in `docs/manual-test-checklist.md` (physical side buttons, raw buttons, tilt, tray menu, hotkey in another app, start with Windows, elevated windows)

---

## PR #4 - Gauntlet round fixes

**Branch:** `feature/gauntlet-fixes` → `main` (merge commit `15c47e5`)

**Summary**
Fixes from the fresh Gauntlet critic: the Buttons page gets a profile picker and the manual override survives switching to the Mouse Manager Pro window; clearing the master hotkey now persists; the macro recorder accepts Esc (cancel) and F12 (stop and keep) and shows a translated status; the combo capture dialog paints its hint; Reset all clears pause; a corrupt config shows a warning; the Test page does not show fake sent keys while paused; the integration recorder ignores real keyboard input.

**Test plan**
- [x] `dotnet test tests/MouseMaster.Tests/MouseMaster.Tests.csproj` → 100/100 pass
- [x] Integration runner → 9/9 pass

---

## PR #5 - Documentation, README assets and project dashboard

**Branch:** `feature/docs-dashboard` → `main` (merge commit `e708e76`)

**Summary**
Adds the README with banner, badges, feature table, architecture diagram and roadmap; project docs (architecture, parity checklist, manual test checklist, GitHub issue and PR texts, push instructions); loop logs; and a static dashboard in `dashboard/` with charts for commits, features, tests and loop rounds. The dashboard is not deployed.

**Test plan**
- [ ] Links in README resolve to existing files
- [ ] SVGs render on GitHub (valid XML, self-contained)
- [ ] `dashboard/index.html` opens from disk and reads `dashboard/data.json`
- [ ] Dashboard generator reproduces `data.json` from git, test results and loop logs
- [ ] No secrets, no remote, nothing deployed

---

## PR #6 - Rename to Mouse Manager Pro, Windows 11 only, quickstart and rebuild

**Branch:** `feature/rename-and-win11` → `main`

**Summary**
- Visible name changed everywhere: window title, tray text and tooltips, About page, dialogs, notifications, default storage folder `%APPDATA%\Mouse Manager Pro`, Run key value, README, docs, SVG assets and dashboard. The exe is now `MouseManagerPro.exe`. Internal C# namespaces stay `MouseMaster.*`.
- Windows 11 only: target framework `net8.0-windows10.0.22000.0`, supported OS platform `10.0.22000.0`, manifest and all docs say Windows 11. The Windows 10 claims are removed.
- Added `QUICKSTART.md` (launch, pick a button, press Save).
- Rebuilt the single-file self-contained exe, reran unit and integration tests and saved the results.
- Wrote non-coder push steps in `docs/github/PUSH.md` (push is blocked because the PC has no GitHub sign-in for git).

**Test plan**
- [x] `dotnet test tests/MouseMaster.Tests/MouseMaster.Tests.csproj` → 100/100 pass
- [x] `dotnet run --project tests/MouseMaster.IntegrationTests/MouseMaster.IntegrationTests.csproj -- --json docs/test-results/integration-results.json` → 9/9 pass
- [x] App starts, window title and sidebar show "Mouse Manager Pro"
- [x] `dist\MouseManagerPro.exe` exists (single file, self-contained, win-x64)

---

## PRs #7 to #16 - Design workstreams (open, not merged)

These branches are based on `design-system` and stay unmerged so they can be reviewed as pull requests. Each branch holds one workstream:

- **#7 `design-system`**: Bench palette and type scale in `Theme.cs`, control states and focus rings in `Controls.cs`, new sidebar and title strip in `MainForm.cs`, `DESIGN.md`, before and after screenshots in `docs/design/`.
- **#8 `buttons-page`**: Buttons page rebuilt with dense rows, hairline panels, keycap chips and keyboard hints.
- **#9 `profiles-page`**: Profiles page rebuilt in the same style.
- **#10 `test-page`**: Test page rebuilt as a readout panel.
- **#11 `settings-about`**: Settings and About pages rebuilt in the same style.
- **#12 `tray-and-dialogs`**: Tray menu and dialogs in the Bench palette.
- **#13 `brand-and-icons`**: New app icon and brand mark (amber tile, mouse body, two side keys).
- **#14 `readme-docs`**: README, QUICKSTART, docs and GitHub texts with plain copy and screenshots of the real app.
- **#15 `dashboard`**: Project dashboard in the Bench design.
- **#16 `accessibility`**: Contrast check, focus rings, tab order and screen reader labels.

No feature was removed and no test was changed. Unit tests stay at 100/100 and the integration runner at 9/9.

---

## PR #20 - Mica UI: WinUI 3 overhaul (branch `feat/mica-ui` → `main`)

**Summary**
- Replaced the WinForms UI with WinUI 3 (Windows App SDK 1.7): Mica backdrop with acrylic fallback, standard title bar, NavigationView with Fluent icons, five pages, ContentDialog prompts and the Ctrl+K / "/" action palette.
- Core engine, actions, profiles, config, localization and tests kept as they are.
- Fixes: #11 flaky engine test, #13 Settings/About tall windows, #15 remaining middle dots. #12 integration runner green on the unlocked desktop.
- Release workflow updated for the WinUI project; version 2.0.0; docs and site images updated.

**Test plan**
- [x] `dotnet test tests/MouseMaster.Tests/MouseMaster.Tests.csproj` → 127/127 pass, 20 runs in a row
- [x] Integration runner → 9/9 pass (3 runs in a row, unlocked desktop)
- [x] `dotnet publish ... -p:Platform=x64 -o publish` → `publish/MouseManagerPro.exe` (single file, self-contained)
