# Start here

Mouse Manager Pro maps mouse buttons to keys, shortcuts and macros on Windows 11. No admin rights needed.

## Open the app
Double-click **Mouse Manager Pro.exe** on your Desktop. The window has five pages: Buttons, Profiles, Test, Settings, About. `Ctrl+1` to `Ctrl+5` switch pages. Closing the window keeps the app in the tray; right-click the tray icon to exit.

## Real-mouse test (6 steps)
1. On **Buttons**, click **Back button (X1)** in the left list.
2. Set a shortcut (for example **PageUp**) and click **Apply**.
3. Open a long web page in your browser (for example Wikipedia).
4. Press the back side button on your mouse. The page scrolls up, like PageUp.
5. Open **Test**, press the same side button again. "Last button" shows Back (X1) and the log shows the key sent.
6. Press `Ctrl+Alt+M` to pause. Press the side button again: nothing is sent. Press `Ctrl+Alt+M` to resume.

Repeat for Forward (X2), wheel tilt, and a second profile linked to one app.

## Push to GitHub
Double-click **1-Push-to-GitHub.bat** in the project folder. Sign in to GitHub in the browser as BlizzardVSCODE. Details: `docs\PUSH-FOR-BEGINNERS.md`.

## Deploy the dashboard
Double-click **2-Deploy-Dashboard.bat** in the project folder. The first time, a browser opens for a Vercel sign-in. The link is printed when it finishes.

## What each file in the root is for
- `1-Push-to-GitHub.bat` - uploads all branches to GitHub (browser sign-in).
- `2-Deploy-Dashboard.bat` - deploys `dashboard/` to Vercel (browser sign-in).
- `QUICKSTART.md` - the app in 3 steps.
- `README.md` - what the app does and how it is built.
- `DESIGN.md` - colours, type, spacing, states of the interface.
- `MouseMaster.slnx` - the Visual Studio solution. Source is in `src\`, tests in `tests\`.
- `dist\MouseManagerPro.exe` - the built single-file app.
- `docs\` - architecture, tests, design, GitHub texts, checklists.
- `dashboard\` - project dashboard page and its README.
- `assets\` - README pictures.
