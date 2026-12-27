# Push to GitHub in 3 steps (no coding needed)

The project is already saved as commits on this PC. These steps copy it to GitHub.

1. Open the project folder and double-click **1-Push-to-GitHub.bat**. A black window opens and starts the upload.
2. The first time, Windows opens a **Connect to GitHub** window (or a browser tab). Click **Sign in with your browser**. Sign in as **BlizzardVSCODE**. GitHub asks **Authorize Git Credential Manager** — click **Authorize** and close the tab. If GitHub asks for a code, copy the code from the black window, paste it in the browser and approve.
3. Go back to the black window. When it says **DONE. All branches are on GitHub now.**, press any key to close it. If it says **ERROR**, the sign-in did not finish: read the lines above, then double-click the file again.

After the push, open https://github.com/BlizzardVSCODE/mouse-manager-pro in a browser. You should see the commits and the branches (`main` and all `feature/*` and design branches). The file `dist\MouseManagerPro.exe` is not in git; upload it on the Releases page if you want a download button.
