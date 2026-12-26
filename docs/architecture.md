# Mouse Manager Pro architecture

Mouse Manager Pro is a .NET 8 WinForms application split into a UI-free core library and a custom-drawn desktop app. The core is unit tested; the app is a thin shell over the controller.

```
src/MouseMaster.Core   — models, keys, interop, app matching, storage, macros, engine, localization
src/MouseMaster.App    — theme kit, controls, dialogs, pages, shell, tray, controller
tests/MouseMaster.Tests            — 100 unit tests against the core
tests/MouseMaster.IntegrationTests — real hook + SendInput runner
```

## Component map

| Area | Files | Responsibility |
| --- | --- | --- |
| Models | `src/MouseMaster.Core/Models/ButtonCatalog.cs`, `Actions.cs`, `Profile.cs`, `AppConfig.cs` | Button numbers (3, 4, 5, 6–20, 30–33), action kinds (`None`, `Disabled`, `Combo`, `Sequence`, `Macro`), validation (`ActionValidator`), profiles, app config, normalization and defaults |
| Keys | `Keys/KeyCombo.cs`, `Keys/InputSender.cs` | Parse and format shortcuts (`Ctrl+Shift+T`, `MediaPlayPause`, `VK_xx`), key catalog and aliases, `IInputSender` with `SendInputKeySender` (real `SendInput`) and `RecordingInputSender` (tests) |
| Interop | `Interop/NativeMethods.cs`, `Interop/ForegroundApp.cs` | Win32 P/Invoke, foreground process name, `ForegroundWatcher` (250 ms timer) |
| App matching | `AppMatching/AppMatcher.cs`, `AppMatching/ProfileResolver.cs` | Normalize process names (`chrome.exe`), match profile app lists, resolve the effective profile and its source |
| Storage | `Storage/ConfigStore.cs`, `Storage/ProfileTransfer.cs` | Load/save `config.json` (System.Text.Json), import/export bundles (`format: "MouseMaster.Profiles"`, max 5 MB, tolerant to bundles, single profiles, arrays and full configs) |
| Macros | `Macros/MacroRecorder.cs` | Turns key events into steps: held keys become one combo step, gaps longer than the delay threshold become delay steps |
| Engine | `Engine/MouseMasterEngine.cs`, `Engine/HookHost.cs`, `Engine/KeyboardCaptureService.cs` | Mapping brain, Win32 hook host, keyboard capture hook for the recording dialogs |
| Localization | `Localization/L.cs` | English and German dictionaries with the same keys (checked by tests); `L.T(key)` and `L.F(key, args)` |
| App shell | `src/MouseMaster.App/MainForm.cs`, `Program.cs` | Borderless window, sidebar with key hints, page switching, window buttons, resize hit-testing, rounded corners, single instance |
| UI controls | `Theme.cs`, `Controls.cs`, `Dialogs.cs` | Bench dark and light palettes, type scale and keycaps, custom-drawn buttons with hover, press and focus states, segmented control, toggle, panels, nav buttons, text box with focus ring, accessible names on every control, themed dialogs |
| App logic | `AppController.cs`, `TrayService.cs`, `StartupManager.cs`, `AppLog.cs` | Profiles and settings operations, hotkey registration, hook enable/retry, tray menu and notifications, "Start with Windows" Run key, error log |
| Pages | `Pages/MappingPage.cs`, `ProfilesPage.cs`, `TestPage.cs`, `SettingsPage.cs`, `AboutPage.cs` | The five screens |

## Button press flow

1. **`HookHost`** runs on a **dedicated STA thread**. It creates a **message-only window** (`HWND_MESSAGE`), installs `WH_MOUSE_LL` with `SetWindowsHookEx`, and registers Raw Input (`RIDEV_INPUTSINK`, usage page 1 / usage 2, mouse) on the same window.
2. The low-level hook sees `WM_XBUTTONDOWN/UP` (buttons 4 and 5), `WM_MBUTTONDOWN/UP` (3), `WM_MOUSEWHEEL` (30/31) and `WM_MOUSEHWHEEL` (32/33).
3. **Injected input is ignored:** if `MSLLHOOKSTRUCT.flags` contains `LLMHF_INJECTED` or `LLMHF_LOWER_IL_INJECTED`, the event is passed straight to Windows. The integration runner opts in with the `processInjected` constructor flag; the app never sets it.
4. For each button event, `HookHost` calls **`IMouseEventSink.ProcessButton(button, isDown, source, isWheel)`** on **`MouseMasterEngine`** and uses the returned boolean to decide whether to return `1` (swallow) or call `CallNextHookEx` (pass through).
5. Raw Input reports are parsed in `HandleRawInput`: button usages from `HidP_GetUsages` (usage page `HID_USAGE_PAGE_BUTTON`) are mapped to button numbers 6–20. Raw buttons are **observed, not swallowed** — they are always passed through, and the engine records them for the Test page and mappings.
6. **`MouseMasterEngine`** looks up the current profile (through a `Func<Profile?>` provider owned by `AppController`), reads the action for the button and acts:

| Action | On press | On release |
| --- | --- | --- |
| `None` | pass through, no keys | pass through |
| `Disabled` | swallow, remember in `_swallowed`, send nothing | swallow, forget |
| `Combo`, `Hold` and not wheel | swallow; keys down through `IInputSender`; state saved in `_held`; optional hold-repeat task (350 ms delay, 55 ms interval) | swallow; keys up in reverse; cancel repeat task |
| `Combo`, `Tap` (or wheel) | swallow; tap the combo | swallow |
| `Sequence` / `Macro` | swallow; start a background task that taps each key step, waits for delay steps, repeats `Repeat` times | swallow (task cancels if the button is released only for hold; sequences run to completion) |

7. **`SendInputKeySender`** builds `INPUT` structs with scan code and virtual key, sends modifiers first, taps or holds the main key, and releases in reverse order. Each macro key tap is held ~12 ms.
8. **`ReleaseAll()`** cancels all running tasks, releases every held combo once (so no key can stay down) and clears held state. It is called on pause, disable, exit and before the hook stops.
9. `HookHost.Stop` unregisters Raw Input, calls `UnhookWindowsHookEx`, posts `WM_QUIT` to its message loop and joins the thread. The host can be started again (the integration runner checks stop/restart).

## Profiles and resolution

`ProfileResolver` (pure, unit tested) decides the effective profile:

1. If `Enabled == false`: no profile, the engine passes everything through.
2. If `AutoMode` is on and `ManualOverrideProfileId` is set: the override profile wins.
3. If `AutoMode` is on: the first profile whose linked app list matches the foreground process wins (`ProfileSource.AutoApp`).
4. Otherwise: the profile selected as default (`ActiveProfileId`).

`ForegroundWatcher` polls every 250 ms and raises `Changed(newProcess)`. `AppController` then calls `ProfileResolver.OnForegroundChanged`, which clears a manual override when the foreground process really changed. Choosing a profile in the tray calls `ProfileResolver.SelectManually`: with auto mode on this sets a temporary override; with auto mode off it becomes the default selection.

Default config: profile **Default** (button 4 → `PageUp`, button 5 → `PageDown`) and profile **Browser** linked to a few browsers (button 4 → `BrowserBack`, 5 → `BrowserForward`, 3 → `Ctrl+T`). A fresh config is created when `config.json` does not exist.

## State and threading

| Thread | Owns | Notes |
| --- | --- | --- |
| UI thread (WinForms) | `MainForm`, pages, dialogs, tray icon, `AppController` public state | All UI updates and controller events are posted back to this thread |
| Hook STA thread (`HookHost`) | Message-only window, `WH_MOUSE_LL`, Raw Input | Pure Win32 message loop; never touches WinForms controls |
| Engine worker tasks | Sequence/macro playback, hold repeat | `Task.Run` with `CancellationTokenSource`, guarded by `_gate`; keys sent through the thread-safe sender |
| Foreground watcher timer | Polling the foreground window | Fires `Changed`; the controller marshals to the UI thread and updates the effective profile used by the engine |
| Keyboard capture (`KeyboardCaptureService`) | Its own `WH_KEYBOARD_LL` hook while a capture dialog is open | Swallows captured keys, ignores injected keys, stops when the dialog closes |

The engine snapshots the action at press time. Editing a profile while a button is held does not corrupt the release path, because release uses the stored `HeldState`.

## Safety rules

- **No stuck keys:** held combos are released on button up, and `ReleaseAll()` releases everything on pause, disable, exit and hook stop. The integration test "ReleaseAll releases held keys" checks this.
- **No self-hooking:** injected mouse input is ignored (`LLMHF_INJECTED`), and the keyboard capture hook only swallows keys while a capture dialog is open.
- **Graceful hook limits:** if `SetWindowsHookEx` fails (for example Windows hook limits), `HookHost.LastError` is set, `AppController.HookError` is exposed, the app shows a message with a hint and keeps running; the hook is retried when the window is shown from the tray or when the user resumes.
- **No admin needed:** the manifest requests `asInvoker`. A non-elevated hook cannot send input into an elevated window; that is a Windows rule, not a bug.
- **Untrusted import:** import rejects files over 5 MB, tolerates malformed JSON, drops invalid button actions with warnings, assigns new ids and unique names, and never overwrites existing profiles.
- **Errors:** unexpected UI-thread and domain exceptions are written to `%APPDATA%\Mouse Manager Pro\error.log` by `AppLog`.

## Storage

`ConfigStore` saves `%APPDATA%\Mouse Manager Pro\config.json` with camelCase JSON: `enabled`, `autoMode`, `activeProfileId`, `manualOverrideProfileId`, `masterHotkey`, `startWithWindows`, `repeatWhileHeld`, `theme`, `language`, `showNotifications`, `profiles[]`. Each profile holds `id`, `name`, `buttons` (number → action), `apps[]`. Writes are best effort and never crash the app.

Export produces a bundle:

```json
{
  "format": "MouseMaster.Profiles",
  "version": 1,
  "exportedAt": "2026-12-26T20:00:00Z",
  "app": "Mouse Manager Pro",
  "profiles": [ { "id": "...", "name": "...", "buttons": { ... }, "apps": [] } ]
}
```

## Localization

All UI text goes through `L.T("key")` or `L.F("key", args)`; `L.cs` holds an English and a German dictionary. `LocalizationTests` asserts that both dictionaries have exactly the same keys and the same placeholder counts, so no string can exist in only one language. Switching language in Settings calls `L.SetLanguage`, rebuilds the pages and repaints the shell — no restart, no satellite assemblies.

## UI architecture

- `MainForm` is borderless (`FormBorderStyle.None`) with custom `WM_NCHITTEST` resize borders, `WM_GETMINMAXINFO` limits, DWM rounded corners on Windows 11 and a a short 6 px settle when pages change.
- `SidebarPanel` shows the brand mark, navigation (`NavButton`s with `Ctrl+1` to `Ctrl+5` hints) and a live status block (status dot, hotkey as keycaps, profile and source, enabled switch, pause or resume button).
- `Theme` exposes `Palette` for dark and light. `Theme.Apply` switches palettes and raises `Changed`; the shell and every cached page implement `ApplyTheme()`.
- Pages derive from `PageBase` and are created lazily by `CreatePage`, cached, and reloaded on language change.
- `Program` enforces a single instance with the mutex `Local\MouseMaster.SingleInstance` and forwards a second start through the event `Local\MouseMaster.ShowWindow`. `--minimized` starts the app hidden in the tray.
