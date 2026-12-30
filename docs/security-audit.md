# Security audit: Mouse Manager Pro

Date: 30 December 2026
Branch: `fix/security-audit`
Skill: 007 (security audit, threat model, hardening and verdict)
Scope: the whole repository at `origin/main` (`f2952fe`): the WinUI 3 app (`src/MouseMaster.App`), the core engine and actions (`src/MouseMaster.Core`), storage/import/export, autostart registry code, the release workflow, the static site in `site/` and `dashboard/`, and the package files.

The 007 review boundary applies: this is an authorised, read-only local audit of this repository, followed by small code fixes. Scores and severities below are triage guidance, not proof of exploitability.

## 1. Summary

Mouse Manager Pro is a local Windows 11 desktop app. It installs low-level mouse and keyboard hooks, remaps mouse buttons to key combos, macros, typed text, program/folder/URL launches and workstation lock. It has no server, no network listener, no IPC endpoint and no accounts. It runs `asInvoker` (no admin rights, see `src/MouseMaster.App/app.manifest:7`).

Main trust boundaries:

1. **Untrusted files and config data** – `config.json`, imported profile JSON (`ProfileTransfer.Import`) and the app's own environment variables. Imported profiles can be shared between PCs, so they are treated as untrusted input.
2. **Windows shell boundary** – `SystemActionLauncher` hands targets to `Process.Start(..., UseShellExecute = true)` / `explorer.exe` (program, folder and URL actions).
3. **Windows input boundary** – global hooks and raw input read real mouse/keyboard events and inject keys with `SendInput`.
4. **Build and release boundary** – `.github/workflows/release.yml` downloads and runs GitHub Actions and publishes an unsigned single-file exe.

Result: 4 real findings in our code (2 Medium, 2 Low). All 4 are fixed on `fix/security-audit` with tests. Several earlier reliability defects had already been fixed in PR #21 and were re-checked here. No Critical or High findings. Residual, accepted risks are listed in section 6.

## 2. Findings

| ID | Severity | Status | Finding | Main location |
|----|----------|--------|---------|---------------|
| SA-01 | Medium | Fixed | Engine ran Sequence/Macro actions without validation (runaway or crashing macros from edited/imported config) | `src/MouseMaster.Core/Engine/MouseMasterEngine.cs:142` |
| SA-02 | Medium | Fixed | Shell arguments from config could contain quotes, control characters or protocol addresses | `src/MouseMaster.Core/Engine/ActionLauncher.cs:43`, `src/MouseMaster.Core/Models/Actions.cs:205` |
| SA-03 | Low | Fixed | Screenshot dev hook accepted a path-traversal file prefix from an environment variable | `src/MouseMaster.App/MainWindow.xaml.cs:454`, `src/MouseMaster.Core/Storage/PathSafety.cs:11` |
| SA-04 | Low | Fixed | Release workflow used mutable action tags instead of pinned commit SHAs | `.github/workflows/release.yml:18` |

### SA-01 (Medium, fixed): Sequence and Macro actions bypassed validation

**Where:** `src/MouseMaster.Core/Engine/MouseMasterEngine.cs:142-160` (before fix, the `ActionKind.Sequence` / `ActionKind.Macro` case in `ProcessButton`); `src/MouseMaster.Core/Models/Actions.cs:126-175, 191, 231-256`; `src/MouseMaster.Core/Storage/ProfileTransfer.cs:74-90`.

**Plain English:** The engine checked text, program, folder, URL and lock actions with `ActionValidator` before running them, but it did not check sequences and macros. A hand-edited `config.json` or an imported profile could contain a macro with a delay above the 10-minute limit (up to about 24 days), thousands of steps, or a `null` step. A `null` step also crashed `Profile.Clone()` and `ButtonAction.Summarize()`.

**Why it matters:** Imported profiles and the config file are untrusted input. A bad or hostile profile could freeze the mapped button in a long-running loop of key taps (denial of service, accidental typing into other apps) or crash the app when the profile is imported or shown. The rest of the app already treated the same limits as mandatory, so this was an inconsistent gap.

**Fix:**
- `ProcessButton` now calls `ActionValidator.Validate(action)` for `Sequence` and `Macro` before `StartSteps`. Invalid actions are not swallowed and send nothing; the event carries the note `invalid action` (same as the other action kinds).
- `ActionValidator` adds `MaxSteps = 500`, rejects more than 500 steps, and rejects `null` steps. `StartSteps` also skips `null` steps.
- `ButtonAction.Clone()`, `Summarize()` and `StartSteps` tolerate `null` step lists and `null` steps.
- Tests: `tests/MouseMaster.Tests/SecurityTests.cs` (`Engine_rejects_a_macro_whose_delay_is_out_of_range`, `Engine_rejects_a_sequence_with_a_null_step_without_throwing`, `Validator_limits_step_count_and_rejects_null_steps`, `Clone_drops_null_steps_...`, `Import_skips_a_profile_button_with_an_out_of_range_macro_delay`).

### SA-02 (Medium, fixed): Shell command-line and protocol injection through program and folder actions

**Where:** `src/MouseMaster.Core/Engine/ActionLauncher.cs:43-61`; `src/MouseMaster.Core/Models/Actions.cs:205-225`.

**Plain English:** The folder action built an explorer command line as `explorer.exe "<path>"`. A folder path containing a double quote `"` breaks the quoting and appends extra explorer arguments. The program action passed any text to `Process.Start` with `UseShellExecute = true`, so it accepted web or protocol addresses (`https://…`, `ms-settings:…`, custom handlers) and line breaks or control characters in the path or arguments. The validator only checked that the text was not empty and under 1000 characters.

**Why it matters:** An imported profile is untrusted input. A crafted profile shared with a user could smuggle extra arguments into `explorer.exe`, open unexpected protocol handlers, or split the command line with a newline. The URL action already restricts targets to `http`/`https` via `ActionValidator.IsWebAddress`, so the program action was a bypass of that rule.

**Fix:**
- `ActionValidator.Validate` for `OpenProgram` rejects control characters (below 0x20 and 0x7F) in the target and arguments, quote characters in the target, and targets containing `://`.
- `ActionValidator.Validate` for `OpenFolder` rejects control characters and quote characters.
- `ActionValidator.HasControlChars(string?)` is the shared check.
- `SystemActionLauncher.OpenProgram` and `OpenFolder` repeat the same checks as a second line of defence before calling `Process.Start`.
- Normal inputs keep working: paths with spaces, quoted arguments (`--flag "value"`) and ordinary folders are still valid (see the tests).
- Tests: `SecurityTests.OpenFolder_validation_rejects_quotes_and_control_characters`, `OpenProgram_validation_blocks_control_characters_and_protocol_addresses`, `Validator_reports_control_characters`.

### SA-03 (Low, fixed): Screenshot dev hook accepted a path-traversal prefix

**Where:** `src/MouseMaster.App/MainWindow.xaml.cs:454-455` (`RunShotsAsync`); new `src/MouseMaster.Core/Storage/PathSafety.cs:11`.

**Plain English:** When the app is started with `MM_SHOT_DIR` set, a design-review hook saves PNG images of the app's own window and exits. The file prefix came from `MM_SHOT_PREFIX` and was joined straight into the output path. A value such as `..\..\somefile` could write or overwrite a PNG outside the chosen folder. `MM_SHOT_THEME` had the same path.

**Why it matters:** The hook is present in release builds. Any local process that can start the app with its own environment variables (same user rights) could choose the folder and, with a crafted prefix, the exact file name, causing existing files to be overwritten with PNG data. Impact is limited because the attacker needs the same user's rights to set the environment, hence Low.

**Fix:**
- Added `PathSafety.SafeFileStem` in Core: keeps only ASCII letters, digits, `-` and `_`, limits the length and removes path separators, dots and `..`, so the result always stays inside the chosen folder.
- `RunShotsAsync` sanitises both `MM_SHOT_PREFIX` and the theme-based prefix with `SafeFileStem`.
- Tests: `PathSafetyTests.Safe_file_stem_removes_path_characters_and_traversal`, `Safe_file_stem_keeps_the_result_inside_its_folder_and_limits_length`.

### SA-04 (Low, fixed): Release workflow used mutable third-party action tags

**Where:** `.github/workflows/release.yml:18, 21, 38`.

**Plain English:** The release job used `actions/checkout@v4`, `actions/setup-dotnet@v4` and `softprops/action-gh-release@v2`. A tag is a moving pointer. If an upstream tag is moved, or an upstream account is compromised, new code runs inside the release job, which has `contents: write` and builds the exe users download.

**Why it matters:** This is a supply-chain risk on the release artifact itself.

**Fix:** All three actions are pinned to full commit SHAs (the SHAs the tags pointed to when audited), with the version kept as a comment:
- `actions/checkout@11d5960a326750d5838078e36cf38b85af677262 # v4`
- `actions/setup-dotnet@67a3573c9a986a3f9c594539f4ab511d57bb3ce9 # v4`
- `softprops/action-gh-release@3bb12739c298aeb8a4eeaf626c5b8d85266b0e65 # v2`

Not covered by a unit test; the workflow YAML was read back and the SHAs come from `git ls-remote` for the tag refs.

## 3. Already fixed before this audit (re-checked)

PR #21 (`fix/profiles-ui-and-audit`) had already fixed some issues that an earlier review found. I checked that they are present on `main` and added no duplicate fix:

- `Profile.Clone` is null-safe for `Name`, `Buttons`, `Apps` and null action values (`src/MouseMaster.Core/Models/Profile.cs:27-35`).
- `ProfileTransfer.Import` wraps each imported profile in a `try/catch`, so one bad profile skips with a warning instead of failing the whole import (`src/MouseMaster.Core/Storage/ProfileTransfer.cs:75-96`).
- `ConfigStore.Save` is serialised with `SaveGate` (`src/MouseMaster.Core/Storage/ConfigStore.cs`).
- `HookHost.Dispose` and `KeyboardCaptureService.Dispose` are idempotent; `ForegroundWatcher` keeps its interval.

## 4. Threat model (STRIDE) and reviewed areas

| Area | STRIDE notes | Result |
|------|--------------|--------|
| `HookHost`, `KeyboardCaptureService` | Spoofing/Tampering: injected input is ignored (`LLMHF_INJECTED`, `LLKHF_INJECTED`) so the app cannot hook itself; callbacks are wrapped in `try/catch` so a mapping error never breaks the system input chain; raw-input buffers are bounds-checked before parsing; `Stop` posts `WM_QUIT` and joins with a timeout. | No finding. Global hooks only swallow buttons the user mapped; the app runs `asInvoker`. |
| `SendInputKeySender` / `TypeText` | Injection: keys are sent with a fixed `MMK` `dwExtraInfo` marker; text uses unicode `SendInput` and is bounded to 2000 chars; no shell involved. | No finding. |
| `OpenUrl` | Injection/Tampering: only absolute `http`/`https` URLs with a host pass `ActionValidator.IsWebAddress`; the check runs on create, on import and again at press time. | No finding. |
| `ConfigStore` | Tampering: config lives in the per-user `%APPDATA%\Mouse Manager Pro`; save writes a temp file then moves it; corrupt config is backed up to `.bak` and falls back to defaults. Config has no secrets (only profile names, mappings, app names, targets). | No finding. |
| `StartupManager` | Elevation/Tampering: writes only `HKCU\...\Run`, value is `"<current exe>" --minimized` with the path quoted, no admin rights needed. | No finding. |
| `Program.cs` single instance | Spoofing: uses `Local\MouseMaster.SingleInstance` mutex and `Local\MouseMaster.ShowWindow` event. Another process in the same Windows session can ask the app to show its window; nothing else. | No finding (accepted, Low impact). |
| `AppMatcher` / `ProfileResolver` | Spoofing: profiles match by process name only, so a process could rename itself to `chrome.exe` to select that profile. It only changes key mappings; no privilege gain. | No finding (design). |
| `AppLog` | Information disclosure: writes exception text to `%APPDATA%\Mouse Manager Pro\error.log`. No secrets or key contents are logged. | No finding. |
| Local HTTP / IPC | None. There is no web server, socket, named pipe or local API in the app. | No finding. |
| Installer | There is no installer; the release is a single self-contained unsigned exe. The install page documents the unsigned "Run anyway" prompt. | Informational (see residual risks). |
| Site and dashboard | Static HTML/CSS/JS in `site/` and `dashboard/`, no server code, no forms posting data. Not deployed by this audit. | No finding. |
| Dependencies | `Microsoft.WindowsAppSDK` 1.7.250606001, `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4948 (app); `Microsoft.NET.Test.Sdk` 17.11.1, `xunit` 2.9.2, `xunit.runner.visualstudio` 2.8.2 (tests). `dotnet list package --vulnerable --include-transitive` reports no vulnerable packages for either project. No `packages.lock.json`. | No finding; lock file recommended. |

## 5. Tests and checks

- Branch point `main` = `f2952fe`. It had 129 unit tests (the brief said 127; PR #21 added 2 before this audit). All 129 passed before the changes.
- After the fixes: `dotnet test tests/MouseMaster.Tests/MouseMaster.Tests.csproj --nologo -v q` → 147 passed, 0 failed (129 existing + 18 new in `tests/MouseMaster.Tests/SecurityTests.cs` and `tests/MouseMaster.Tests/PathSafetyTests.cs`).
- `dotnet list package --vulnerable --include-transitive` → no vulnerable packages.
- The WinUI app project (`src/MouseMaster.App`) could not be built on this PC because the system drive was full (about 300 MB free); the build failed only in the file-copy step with "not enough space on the disk". The app code change is small (one `using` and two calls to `PathSafety.SafeFileStem`). Build and run the app on a machine with disk space to confirm it.

## 6. Residual risks and recommendations (not changed here)

1. **Imported profiles can still contain `OpenProgram` / `TypeText` actions (Low, accepted design).** They run only after the user imports the profile, activates or links it, and presses the mapped mouse button; the UI shows the target. A future improvement is to warn during import when a profile contains program-launch actions.
2. **UNC paths (Low, accepted).** `OpenFolder` and `OpenProgram` still allow `\\server\share` paths, which can make Windows contact a remote SMB host (NTLM leak) if a malicious imported profile is used. Blocking `\\` prefixes would prevent this but also blocks legitimate network shares.
3. **App matching by process name only (Info).** Any process can claim a linked app's name to select a profile; impact is limited to key mappings.
4. **Screenshot hook stays in release builds (Low).** After SA-03 it can only write PNGs of the app's own window inside the folder given by `MM_SHOT_DIR`, then exits. It needs another local process with the same user rights to set the environment. Consider compiling it only in Debug builds.
5. **Release workflow manual dispatch (Low).** `tag_name` falls back to `v2.0.0` on `workflow_dispatch`, so a manual run republishes to that release. Confirm this is intended or require a tag.
6. **Unsigned exe (Info).** No code-signing certificate; users see SmartScreen. Documented on the install page.
7. **No NuGet lock file (Info).** Exact versions are pinned in the project files, but transitive versions are restored fresh. Consider enabling `RestorePackagesWithLockFile`.

## 7. 007 scoring (heuristic)

| Domain | Weight | Score | Note |
|--------|--------|-------|------|
| Secrets and credentials | 20% | 98 | No secrets in the repo; no credentials handled. |
| Input validation | 15% | 80 | Import, config, actions validated; UNC and shell-execute design limits remain. |
| AuthN / AuthZ | 15% | 95 | Local single-user app, no accounts; asInvoker, no admin. |
| Data protection | 15% | 90 | Per-user config, no sensitive data; config not encrypted (not needed). |
| Resilience | 10% | 88 | Null-safe parsing, atomic locked save, limits on macro size; app build check blocked by disk space. |
| Monitoring | 10% | 75 | Local `error.log` only; no audit log (not required for a desktop tool). |
| Supply chain | 10% | 85 | Actions pinned to SHAs; dependencies no known CVEs; no lock file. |
| Compliance | 5% | 85 | No OWASP Web/API surface; desktop and static site reviewed. |

Weighted score: **89 / 100** – "Approved with caveats" (heuristic; human review still needed).
Verdict after fixes: no open Critical, High or Medium findings in our code. Remaining items are Low/Info or accepted design trade-offs.
