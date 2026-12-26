# Pushing MouseMaster to GitHub

Nothing in this repository has been pushed anywhere. `gh auth status` reports **not logged in**, no git remote is configured, and all work is local on branch `main`.

Local branches:

| Branch | Content |
| --- | --- |
| `main` | everything, includes the local merge commits for PR #1–#3 |
| `feature/core-engine` | core library, engine, tests |
| `feature/integration-tests` | integration runner (PR #2) |
| `feature/app-ui` | WinForms app (PR #3) |

`dist/` is gitignored, so `dist\MouseMaster.exe` is **not** in git history. Attach it to a GitHub Release instead.

## 1. Log in

```powershell
gh auth login
gh auth status
```

## 2. Create the public repository and push

```powershell
# from the project folder (the one that contains MouseMaster.slnx)
gh repo create BlizzardVSCODE/mouse-manager-pro --public --source=. --remote=origin --description "MouseMaster - free, modern, open-source clone of Mouse Manager and Advanced Mouse Manager for Windows 10/11"

git push -u origin main
git push origin feature/core-engine feature/integration-tests feature/app-ui
```

If the repository already exists on GitHub:

```powershell
git remote add origin https://github.com/BlizzardVSCODE/mouse-manager-pro.git
git push -u origin main
git push origin feature/core-engine feature/integration-tests feature/app-ui
```

Do not touch any other repository.

## 3. Upload the exe as a release asset

`dist\MouseMaster.exe` is about 66 MB and gitignored. Create a release and attach it:

```powershell
gh release create v1.0.0 dist/MouseMaster.exe --title "MouseMaster v1.0.0" --notes "First public build: single self-contained win-x64 exe, no .NET install, no admin rights. See README for the test status and manual test checklist."
```

## 4. Labels, issues and PRs

Labels used by the issue texts:

```powershell
gh label create feature --color 4C8DFF
gh label create engine --color 1D305C
gh label create ui --color 3DDC97
gh label create tray --color 0E9F6E
gh label create storage --color 8C9AB5
gh label create app-matching --color 7FAEFF
gh label create l10n --color F5A524
gh label create build --color 243049
gh label create packaging --color 243049
gh label create testing --color 3DDC97
gh label create docs --color 8C9AB5
gh label create safety --color FF6B6B
gh label create design --color F5A524
gh label create hardware --color FF6B6B
gh label create "priority: high" --color FF6B6B
```

Issues: the full texts are in [ISSUES.md](ISSUES.md). They are numbered 1–16 locally and can be created with `gh issue create --title "..." --label "..." --body-file ...` (or copied from that file). After creating an issue, add it to a project or milestone if you use them.

PRs: texts are in [PULL_REQUESTS.md](PULL_REQUESTS.md).

**Important about PR order:** the three feature branches are already merged into `main` locally (merge commits `Merge PR #2` and `Merge PR #3`, plus the PR #1 content). GitHub rejects a PR when the head branch has no commits that are missing from the base branch. So:

- **Option A (recommended):** push `main` as it is. The merge commits are the record; the PR texts stay as documentation. Open new PRs for future work.
- **Option B (real PR history):** before pushing `main`, push only the feature branches, open the PRs with `gh pr create --base main --head feature/app-ui ...` (they will show the full diffs), and merge them on GitHub; then push `main` (or reset `main` to the first commit and merge each PR on GitHub). This rewrites the local merge commits, so only do it deliberately.

## 5. Dashboard (later)

The dashboard in `dashboard/` is a static site and is **not deployed**. When you want it public:

```powershell
cd dashboard
vercel --prod
```

Then replace the relative dashboard link in `README.md` with the Vercel URL.
