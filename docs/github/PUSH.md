# Push Mouse Manager Pro to GitHub - steps for non-coders

Repository (already exists, empty): https://github.com/BlizzardVSCODE/mouse-manager-pro
Remote `origin` is already set in this folder to `https://github.com/BlizzardVSCODE/mouse-manager-pro.git`.

## Why this was not pushed automatically

The PC has no GitHub sign-in for git yet:

- `gh auth status` → `You are not logged into any GitHub hosts. To log in, run: gh auth login`
- `git push -u origin main` →
  `fatal: Cannot prompt because user interactivity has been disabled.`
  `fatal: could not read Username for 'https://github.com': terminal prompts disabled`

The Freebuff Desktop GitHub connection (account `BlizzardVSCODE`) can call GitHub's web API (issues, pulls, files) but it does **not** give git credentials, so it cannot push commits with their history. No token or password is needed for the steps below.

## What is ready to push

- `main` with all commits and merges
- Branches: `feature/core-engine`, `feature/integration-tests`, `feature/app-ui`, `feature/gauntlet-fixes`, `feature/docs-dashboard`, `feature/rename-and-win11`
- Design branches (not merged, ready for pull requests): `design-system`, `buttons-page`, `profiles-page`, `test-page`, `settings-about`, `tray-and-dialogs`, `brand-and-icons`, `readme-docs`, `dashboard`, `accessibility`
- `dist\MouseManagerPro.exe` is not in git (it is a build output). Attach it to a release (step 8).

## Option A - Git Bash and sign in through the browser (about 5 minutes)

1. Open File Explorer and go to this folder:
   `C:\Users\blizz\.config\freebuff-desktop\local-projects\e9fc270c-08b4-42e1-ad9f-c24fae17cb38`
2. Right-click an empty spot in the folder and click **Open Git Bash here**.
3. Type this and press Enter:
   `git push -u origin main`
4. A window **Connect to GitHub** may open. Click **Sign in with your browser**. Sign in as **BlizzardVSCODE** and click **Authorize**. (If a black window asks for a username and password, close it and use Option B.)
5. Type this and press Enter:
   `git push origin --all`
   Wait until Git lists every branch as `[new branch]`.
6. Open https://github.com/BlizzardVSCODE/mouse-manager-pro in your browser. You should see all commits, the branches and the README.
7. Optional, for issues: install GitHub CLI from https://cli.github.com, then in Git Bash type `gh auth login`, choose **GitHub.com** → **HTTPS** → **Login with a web browser**, press Enter, copy the code into the browser and approve.
8. Optional, for the download: on the repo page click **Releases → Draft a new release**, tag `v1.0.0`, title `Mouse Manager Pro 1.0.0`, and attach `dist\MouseManagerPro.exe`. Click **Publish release**.

## Option B - GitHub Desktop (no commands)

1. Install **GitHub Desktop** from https://desktop.github.com and sign in as **BlizzardVSCODE**.
2. Click **File → Add local repository… → Choose…**, pick the folder
   `C:\Users\blizz\.config\freebuff-desktop\local-projects\e9fc270c-08b4-42e1-ad9f-c24fae17cb38`, then click **Add repository**.
3. Click **Push origin** to push `main`.
4. Repeat for each branch: open the **Current branch** list, pick the branch, click **Push origin**:
   `feature/core-engine`, `feature/integration-tests`, `feature/app-ui`, `feature/gauntlet-fixes`, `feature/docs-dashboard`, `feature/rename-and-win11`, and the design branches `design-system`, `buttons-page`, `profiles-page`, `test-page`, `settings-about`, `tray-and-dialogs`, `brand-and-icons`, `readme-docs`, `dashboard`, `accessibility`.
5. To upload the exe: on the repo website open **Releases → Draft a new release**, tag `v1.0.0`, attach `dist\MouseManagerPro.exe`, click **Publish release**.

## Issues and pull requests

- **Issues**: the 16 issue texts with titles, labels and acceptance criteria are in [ISSUES.md](ISSUES.md). After step 7 of Option A, create them from Git Bash with `gh issue create --title "…" --body-file …`, or on the website click **Issues → New issue** and copy the title and body from ISSUES.md.
- **Pull requests**: the PR texts are in [PULL_REQUESTS.md](PULL_REQUESTS.md). The feature branches were already merged into `main` locally (merge commits `Merge PR #n: …`), so GitHub will show no diff and cannot open new pull requests from them. The design branches (#7 to #16) are not merged, so you can open real pull requests from them on GitHub after pushing.
