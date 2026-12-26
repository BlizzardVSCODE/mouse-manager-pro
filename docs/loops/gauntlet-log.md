# Gauntlet loop log

The Gauntlet loop runs beside Ralph: a builder makes the real artifact, a fresh
critic that never sees the builder's reasoning compares it against the bar (the
real Mouse Manager and Advanced Mouse Manager feature list plus the user's
quality bar), names the single biggest gap, and the builder fixes it. Repeat
until every feature passes.

## Round 1 — first critic pass

Critic: fresh sub-agent, read the repository only, ran the unit tests (98/98
passed), did not run the integration runner and changed no files.

Gap: Mapping editor could only edit the effective profile, and in auto mode a
linked profile can never be effective while the Mouse Manager Pro window is in front
(focusing Mouse Manager Pro is a foreground change, so the manual override is dropped
before the user can press anything). The only workaround was "Use as default",
which silently changes another setting.

Fix:
- Core: `ProfileResolver.OnForegroundChanged` takes `ignoreProcess`; switching
  to the remapper's own process never clears the manual override (new unit test
  `Manual_override_survives_switching_to_the_remapper_own_window`).
- UI: the Buttons page header pill now opens a "Choose a profile to edit"
  dialog (`ChoiceDialog`). The page edits the picked profile (or follows the
  active profile by default); the pill shows which profile is being edited.
- AppController passes its own process name to the resolver.

Other gaps from the same pass, all fixed:
1. Clearing the master hotkey did not survive a restart (Normalize reset an
   explicit empty string to Ctrl+Alt+M). Now only a missing value gets the
   default; new unit test `Explicit_empty_master_hotkey_survives_a_round_trip`.
2. Macro recorder swallowed Esc and had no keyboard stop key. Esc now cancels,
   F12 stops and keeps the recorded steps; neither key becomes a step.
3. Combo capture dialog ignored its hint argument (master hotkey dialog never
   showed "Backspace clears"). The hint is now painted.
4. "Reset all settings" could leave the engine paused. ResetAll clears the pause
   state.
5. German UI leaked English in the macro recorder status line. Replaced with
   EN/DE strings (`mapping.recordStatus`).
6. A corrupt config was reset silently. `AppController` stores the load warning
   and the main window shows it once after starting (`error.configReset`).
7. Test page showed "PageUp (Paused)" in the "Keys sent" column although nothing
   was sent. While paused the keys column stays empty and the result column says
   "Yes · Paused".
8. Loop logs and docs/dashboard were uncommitted at review time; handled in
   Round 2 / Ralph Round 5.

Tests: 100/100 unit tests pass.

Commit: fix(gauntlet): profile picker, override survival, hotkey clear, recorder
keys and error reporting.

## Round 2 — second critic pass (verification focus)

Gap: the real hook path was flaky when the person at the PC typed on the
keyboard during the run: the integration runner's keyboard recorder counted
real (non-injected) key events, so tests 3, 5 and 6 failed with extra events
from the user's typing (e.g. `46v,46^`). The engine itself was not at fault.

Fix: `TestKeyHook` now records only injected key events (what Mouse Manager Pro sends
with SendInput, which is exactly what the tests assert); real keyboard input is
ignored. Reran the runner twice: 9/9 passed both times.

Tests: 100/100 unit tests; 9/9 integration tests pass. App rebuilt and
republished: dist\MouseManagerPro.exe (2026-12-26 21:45, 66,042,109 bytes).
Verified on screen after the fixes: Buttons page shows the "Editing profile"
pill with the profile picker affordance; Profiles, Test, Settings and About
pages were re-checked in light theme and German.

Remaining gaps are hardware-only and are listed in
docs/manual-test-checklist.md: physical side buttons mapped end-to-end in a
third-party app, raw buttons 6+, tilt wheel, macro recorder with real keys,
tray menu clicks, start-with-Windows effect, single-instance re-show,
elevated windows and hook-recovery behaviour.
