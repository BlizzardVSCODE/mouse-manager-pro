# Manual test checklist (real mouse)

Use this list on a Windows 11 PC with a mouse that has side buttons, and if possible a tilt wheel and a gaming mouse with extra buttons.

**Before you start**

- Run `dist\MouseManagerPro.exe` (no admin rights needed).
- Keep a text editor (Notepad) open in a second window to see the keys that arrive.
- On the **Test** page, the live tiles show each press and the recent events list shows whether it was handled and which keys were sent.
- Config is stored in `%APPDATA%\Mouse Manager Pro\config.json`. Unexpected errors are written to `%APPDATA%\Mouse Manager Pro\error.log`.
- To start from a clean state: tray icon → **Exit**, then delete or rename `config.json`.
- To check a hotkey or a macro without side effects, use keys that are safe in Notepad (for example `F13`-`F16` if your keyboard has them, or plain letters).

Tick each box only when the "Expected" result happens.

## 1. Basic mapping - side buttons

- [ ] **1.1 Map button 4 to a shortcut.** Buttons page → **Back button (X1)** → **Shortcut** → **Record shortcut** → press `Ctrl+Shift+T` → **Hold** → **Apply**. Click into Notepad and press the physical back/X1 button.
  - **Expected:** Notepad receives `Ctrl+Shift+T`; the X1 "Back" action does not happen in Explorer (try it in File Explorer too).
- [ ] **1.2 Map button 5 to a single key.** Map **Forward button (X2)** to `F2`, **Tap** → **Apply**. Press X2 in Notepad.
  - **Expected:** one `F2` per press.
- [ ] **1.3 Hold vs tap.** Map button 4 to `A` in **Hold** mode, press and keep holding the mouse button for ~2 seconds, then release.
  - **Expected:** `A` key-down arrives on press and key-up on release; no repeated `A`s unless **Repeat held shortcuts** is on. With **Tap** mode, one `A` per press.
- [ ] **1.4 Disable a button.** Set button 4 to **Disable** → **Apply**. Press it in File Explorer.
  - **Expected:** nothing happens - no navigation, no keys.
- [ ] **1.5 Pass through.** Click **Reset to pass through** (or **Durchlassen**) → **Apply**. Press the button in File Explorer.
  - **Expected:** the normal Back/Forward function works again.

## 2. Wheel click, wheel and tilt

- [ ] **2.1 Middle button.** Map **Wheel click (3)** to `F3` (Tap) → **Apply**. Press the wheel down in Notepad.
  - **Expected:** `F3` arrives; no autoscroll icon appears.
- [ ] **2.2 Scroll wheel up/down.** Map **Scroll up** to `F4` and **Scroll down** to `F5` (Tap) → **Apply**. Scroll up and down in Notepad.
  - **Expected:** each notch sends one tap; the text does **not** scroll.
- [ ] **2.3 Reset wheel.** Reset both to pass through → **Apply**. Scroll in Notepad.
  - **Expected:** normal scrolling returns.
- [ ] **2.4 Tilt wheel** (needs a tilt-wheel mouse). Map **Tilt left** to `F13` and **Tilt right** to `F14` (Tap) → **Apply**. Tilt the wheel in Notepad.
  - **Expected:** one tap per tilt in each direction; no horizontal scroll.

## 3. Extra buttons on a gaming mouse (Raw Input)

- [ ] **3.1** On the **Test** page, press an extra button (button 6 or higher, e.g. a side "sniper" or "DPI" button that Windows normally ignores).
  - **Expected:** a tile for that raw button appears with a press count. Note: raw buttons are observed, not swallowed - the mouse's own software still sees them.
- [ ] **3.2 Map it.** Find the button under **Extra buttons (Raw Input)** on the Buttons page (for example button 6), map it to a key (Tap) → **Apply**, press it in Notepad.
  - **Expected:** the key arrives. If no extra button appears in the list, the mouse does not report it over HID (many mice handle extra buttons inside their vendor software) - note the model here: ____________.

## 4. Sequences and macros

- [ ] **4.1 Sequence.** On button 4 choose **Sequence** → **Add key** `H`, **Add key** `I` → **Apply**. Press button 4 in Notepad.
  - **Expected:** `H` then `I` appear, in order.
- [ ] **4.2 Delays.** Add **Add delay** `500` between them → **Apply**. Press in Notepad with a stopwatch feel.
  - **Expected:** about half a second between `H` and `I`.
- [ ] **4.3 Macro with repeat.** Choose **Macro**, steps `X`, delay `100`, repeat `3` → **Apply**. Press in Notepad.
  - **Expected:** `XXX` (3 repeats of the full step list). Adjust with the up/down/delete icons in the step list; double-click a step to edit it.
- [ ] **4.4 Macro recorder.** Choose **Macro** → **Record macro**. Type `A B` slowly with a pause, press a combo like `Ctrl+C`, then stop recording. Review the steps and **Apply**.
  - **Expected:** steps contain keys/combo and a pause step for the gap; pressing the mouse button replays them in Notepad. (`Esc` cancels capture; the dialog should show what it recorded.)
- [ ] **4.5 Invalid input is rejected.** Try to record an empty shortcut or apply an empty sequence.
  - **Expected:** a clear message and nothing is saved.

## 5. Profiles and JSON

- [ ] **5.1 Add.** Profiles page → **New profile** → name it "Test" → **Add**. It appears in the list.
  - **Expected:** new profile selected, default mappings present, 0 or few mapped buttons.
- [ ] **5.2 Rename / duplicate / delete.** Rename "Test" to "Test 2"; duplicate it; delete the copy. Delete the last remaining profile.
  - **Expected:** each works; deleting the only profile is refused with a message.
- [ ] **5.3 Set default.** Select "Default" → **Use as default**. Click a profile row that is not active, then switch back via the tray.
  - **Expected:** "Default" badge moves; sidebar shows the active profile.
- [ ] **5.4 Export all.** **Export all** → save to a file. Open the JSON.
  - **Expected:** `"format": "MouseMaster.Profiles"` and all profiles; a confirmation line appears under the buttons.
- [ ] **5.5 Export one.** Select a profile → **Export** (bottom right).
  - **Expected:** file contains only that profile.
- [ ] **5.6 Import.** Delete or change the exported file in a copy, then **Import JSON** with the original.
  - **Expected:** profiles are added with unique names (`Default (2)` etc.) and a summary appears; existing profiles are unchanged.
- [ ] **5.7 Bad import.** Import a text file that is not JSON, and a JSON file with a wrong action for a button.
  - **Expected:** an error message for the text file; invalid button actions are dropped with a warning, the rest is imported.

## 6. Per-app profiles and manual override

- [ ] **6.1 Link an app.** Profiles page → select "Browser" → **Link app** → type `notepad.exe`. Link the "Default" profile to something else or leave it unlinked.
  - **Expected:** `notepad.exe` appears as a chip with an × to unlink.
- [ ] **6.2 Auto switch.** With **Switch profiles by app** on, focus Notepad.
  - **Expected:** within a fraction of a second the sidebar profile line shows "Browser" with "(auto)"; a button mapped to `BrowserBack`/`Ctrl+T` acts accordingly. Switch to another app → back to the default profile.
- [ ] **6.3 Same app in second profile.** Link `notepad.exe` to another profile.
  - **Expected:** a message says it was moved from the first profile.
- [ ] **6.4 Manual override.** Tray icon → choose the "Default" profile while Notepad is in front.
  - **Expected:** the sidebar shows the override; a banner appears on the Profiles page with **Back to auto**. Switch to another app.
    - **Expected:** the override clears automatically.
- [ ] **6.5 Clear override.** Repeat 6.4, then click **Back to auto** on the Profiles page.
  - **Expected:** the auto profile returns immediately.
- [ ] **6.6 Unlink.** Click the × on a linked app chip.
  - **Expected:** chip disappears; auto mode no longer switches for that app.

## 7. Tray, startup, enable, hotkey

- [ ] **7.1 Tray menu.** Right-click the Mouse Manager Pro tray icon.
  - **Expected:** menu shows Pause/Resume, profiles (radio), Open Mouse Manager Pro, Start with Windows?, Exit; current profile is ticked.
- [ ] **7.2 Switch from tray.** Pick another profile from the tray menu.
  - **Expected:** active profile changes (see 6.4 for auto-mode override behaviour).
- [ ] **7.3 Close to tray.** Click the window ×.
  - **Expected:** window hides, app keeps running, a tray notification appears (if notifications are on). Tray → **Open Mouse Manager Pro** or double-click the tray icon brings it back.
- [ ] **7.4 Single instance.** Start `dist\MouseManagerPro.exe` a second time while the app runs.
  - **Expected:** no second process stays running; the first window is shown in front.
- [ ] **7.5 Enable toggle.** Turn **Enabled** off in the sidebar (or tray → Disable).
  - **Expected:** mapped buttons act normally (pass through), sidebar shows "Off"; turn back on → mappings return.
- [ ] **7.6 Master hotkey.** Press `Ctrl+Alt+M` while Notepad is in front.
  - **Expected:** sidebar switches to Paused and a notification shows; mapped buttons pass through. Press again → Active.
- [ ] **7.7 Hotkey when disabled.** Disable the app, then press `Ctrl+Alt+M`.
  - **Expected:** the app is enabled again.
- [ ] **7.8 Change and clear hotkey.** Settings → **Change** → press `Ctrl+Alt+Shift+P`; test it; then **Clear**; press the old and new hotkeys.
  - **Expected:** new hotkey works, old one stops; after Clear there is no hotkey and the label says so; re-assigning the default works. A conflicting combo shows an error and keeps the old hotkey.
- [ ] **7.9 Start with Windows.** Turn **Start with Windows** on, open Task Manager → Startup apps (or `regedit` → `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`), then sign out and back in.
  - **Expected:** `Mouse Manager Pro` with `--minimized` appears in the Run key; after sign-in the app runs silently in the tray, window hidden. Turn the toggle off → entry is removed.

## 8. Theme, language, settings, about

- [ ] **8.1 Theme.** Settings → **Light**, then **Dark**, then **Follow Windows**; change Windows app mode while on Follow Windows.
  - **Expected:** the whole app repaints at once (sidebar, pages, dialogs).
- [ ] **8.2 Language.** Settings → **Deutsch**, then **English**.
  - **Expected:** every page, button, dialog and tray menu is translated; no mixed-language text; no clipping of long German labels.
- [ ] **8.3 Persistence.** Change theme, language, a profile; quit from the tray and start again.
  - **Expected:** all changes are kept (`config.json` updated).
- [ ] **8.4 Open folder.** Settings → **Open folder**.
  - **Expected:** Explorer opens `%APPDATA%\Mouse Manager Pro`.
- [ ] **8.5 Reset all settings.** Settings → **Reset all settings** → confirm.
  - **Expected:** defaults return (Default + Browser profiles, dark/system theme, English, `Ctrl+Alt+M`).
- [ ] **8.6 About page.** Open About.
  - **Expected:** version pill (`v1.0.0 · MIT`), feature list, engine and platform lines, credits.

## 9. Test page

- [ ] **9.1 Live buttons.** Open Test; press each mapped and unmapped button; scroll and tilt.
  - **Expected:** tiles increment press counts; recent events show time, "Detected", result (Handled / Passed through) and keys sent; the **Keys sent** panel shows the last combo as keycaps.
- [ ] **9.2 While paused.** Pause with the hotkey, press a mapped button.
  - **Expected:** the press still shows on the Test page, marked as handled with a "(Paused)" note; the app itself sees the normal button.
- [ ] **9.3 Clear.** Click **Clear**.
  - **Expected:** recent events list and "Keys sent" reset.

## 10. Safety

- [ ] **10.1 No stuck keys on pause.** Hold a mapped button 4 (Hold mode, e.g. `Ctrl+Shift`), keep holding it and press `Ctrl+Alt+M`.
  - **Expected:** the keys are released immediately; the PC keyboard is not stuck (type in Notepad to confirm).
- [ ] **10.2 No stuck keys on disable.** Hold the button, then disable via tray/sidebar.
  - **Expected:** keys released.
- [ ] **10.3 No double-firing.** With the app running, inject a synthetic click with another tool (for example AutoHotkey `Click`), or click normally inside Mouse Manager Pro's own window.
  - **Expected:** left-click is never remapped; injected mouse button events are ignored by the engine (Test page does not show them as handled).
- [ ] **10.4 Exit releases keys.** Hold the mapped button, then tray → Exit (confirm).
  - **Expected:** keys released, process exits, buttons work normally after exit.
- [ ] **10.5 Elevated windows.** Map button 4 to `F2`; open an elevated app (Task Manager → Run as administrator) and press the button.
  - **Expected:** Windows blocks a non-elevated hook from sending keys into an elevated window: the button does nothing there. Note what you see; this is a Windows restriction, not a bug. (Known limitation.)
- [ ] **10.6 Hook recovery.** Optional/advanced: use another tool to remove hooks or exhaust hook slots, or just lock/unlock Windows (`Win+L`) and resume, then check the Test page.
  - **Expected:** after unlock/resume, mapped buttons still work; if the hook was lost, showing the window or resuming retries it and a message appears if it still fails.

## 11. Packaging

- [ ] **11.1 Fresh PC / no .NET.** Copy only `dist\MouseManagerPro.exe` to a Windows 11 machine without .NET 8 installed and run it.
  - **Expected:** the app starts. File size is about 69 MB.
- [ ] **11.2 No admin.** Run it as a standard user.
  - **Expected:** everything above works except sending keys into elevated windows (10.5).
- [ ] **11.3 Error log.** (Optional) If something goes wrong, check `%APPDATA%\Mouse Manager Pro\error.log`; it should be absent or contain only real errors.

## Result record

| Date | Windows build | Mouse model | Tester | Passed / failed notes |
| --- | --- | --- | --- | --- |
|  |  |  |  |  |
