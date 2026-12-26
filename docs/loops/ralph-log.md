# Ralph loop log

The Ralph loop feeds the same goal prompt round after round. Each round starts
by reading the files and git history left by the previous round, checks the
goal list (all 12 features plus quality bars), fixes what is missing, and
commits. The loop ends only when the completion promise is truly met.

Completion promise: `DONE` — every feature is implemented, automated tests pass,
the single exe is built, docs and dashboard exist, and the remaining items are
only those that need a physical mouse on the real PC.

## Round 1 — build the core and the engine (feature/core-engine)

Gap: no code existed yet. The original Mouse Manager source and the paid app's
README had to be studied first to learn the real behaviour (hold-down/up
mapping with timers, "Disabled" meaning swallow and send nothing, auto-repeat
and keyboard-delay settings, no per-app switching in the free version).

Fix: implemented the Core library: button catalog (3, 4, 5, 6..20 raw,
30..33 wheel/tilt), action model (none, disabled, combo hold/tap, sequence,
macro with delays and repeat), key-combo parser with media keys, SendInput key
sender, foreground app watcher, app matcher and profile resolver, JSON config
store and profile import/export bundle, macro recorder, low-level mouse hook
host on a dedicated STA thread with WH_MOUSE_LL + Raw Input HID buttons, and
the mouse engine with stuck-key protection and injected-input filtering.

Tests: build succeeded; behaviour covered by unit tests added in round 2.

Commit: core skeleton, models, keys/input sender, interop/localization, app
matching/storage/macro, engine/hook host (feature/core-engine).

## Round 2 — tests and the real hook path

Gap: the core had no automated proof, and the hook + SendInput path was never
executed on Windows.

Fix: added 98 unit tests (keys, actions, profiles, app matching, storage,
macro recorder, engine, EN/DE key parity) and an integration runner that
installs the real WH_MOUSE_LL hook and Raw Input, injects mouse buttons with
SendInput under the test-only `processInjected` flag, and records the keys sent
with a low-level keyboard hook. 98/98 unit tests and 9/9 integration tests
passed on 2026-12-26.

Tests: 98/98 unit, 9/9 integration.

Commit: test(integration): add real hook + SendInput runner, 9/9 passing
(feature/integration-tests), merged as PR #2.

## Round 3 — the app (design artifact, WinForms UI, tray, settings)

Gap: no user interface existed. The look had to be modern, not default WinForms,
with dark and light themes and smooth motion.

Fix: designed all screens in Freebuff design first ("Mouse Manager Pro — App Screens",
6 boards: dark Buttons, Profiles, Test, Settings, About and light Buttons).
Implemented the theme kit (tokens from the design artifact), custom-drawn
controls, themed dialogs, AppController, TrayService, StartupManager, borderless
MainForm with sidebar + live status card + slide transitions, single-instance
handling, and the five pages. Built the single-file self-contained exe
dist\MouseManagerPro.exe and checked every page on screen in dark theme, then
switched to light theme and German live; confirmed config.json was written.

Tests: app build succeeded; all 5 pages rendered; live theme/language switch
seen; config persisted. Dialogs were not clicked through by hand (input
automation on this PC is unreliable while the user is working).

Commit: feature/app-ui (5 commits), merged as PR #3.

## Round 4 — Gauntlet critic round

Gap: the fresh Gauntlet critic found one big gap and eight smaller ones. The big
one: the Buttons page could only edit the effective profile, and opening the
Mouse Manager Pro window cleared the manual override in auto mode, so a per-app
profile (e.g. Browser linked to chrome.exe) could not be edited without changing
the default profile.

Fix: the ghost-input/override and the test robustness are listed in the Gauntlet
log; all code gaps were fixed before this round closed (see gauntlet-log.md,
Round 1 and Round 2). Unit tests went from 98 to 100 and pass; the integration
runner was made immune to real keyboard input by the person at the PC and
passed 9/9 again.

Tests: 100/100 unit, 9/9 integration.

Commit: fix(gauntlet): profile picker, override survival, hotkey clear, recorder
keys and error reporting.

## Round 5 — docs, dashboard and final verification

Gap: README, docs folder, SVG stats, GitHub issue/PR texts and the dashboard
were missing, and the dashboard data was stale.

Fix: README with banner, badges, feature table, architecture diagram and
roadmap; docs (architecture, parity checklist, manual test checklist, GitHub
texts, loop logs); dashboard in dashboard\ with generator, data and Vercel
config (not deployed); refreshed data after the loop rounds and the new
commits.

Tests: final build + publish succeeded; exe at dist\MouseManagerPro.exe; unit and
integration results recorded in docs/test-results.

Completion promise: DONE for everything that can be built and tested on this PC.
Not claimed: physical side buttons, raw buttons 6+, tilt wheel, macro recording
with real keys, tray menu clicks, start-with-Windows and elevated windows still
need the manual checklist with a real mouse.
