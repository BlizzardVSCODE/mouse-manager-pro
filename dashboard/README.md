# MouseMaster — Project Dashboard

A small, static project dashboard for MouseMaster. It shows commits, feature status, test results, loop rounds and build stats. It is **not deployed yet**. Everything works offline (no CDN, no external requests, no build step).

## What it shows

| Panel | Data source |
| --- | --- |
| KPI cards | commits, unit + integration tests, features, loop rounds, exe size, pass rate |
| Feature checklist | 12 requested features with `Done · verified` / `Done · needs real mouse` / `In progress` chips |
| Test results | unit tests (xUnit) and the integration runner (`docs/test-results/integration-results.json`) |
| Commit activity | commits per day for the last 14 days (zero days included) + recent commits + branches |
| Commits by type | donut chart of conventional prefixes (`feat`, `fix`, `test`, `docs`, `chore`, `refactor`, `merge`), C# line count, exe size |
| Loop rounds | Ralph and Gauntlet rounds parsed from `docs/loops/ralph-log.md` and `docs/loops/gauntlet-log.md` |

All numbers come from `data.json`; `index.html` has no hardcoded statistics.

## Files

- `index.html` — the dashboard (inline CSS + JS, inline SVG charts and icons).
- `data.json` — generated data (UTF-8, no BOM). Committed so the page works as-is.
- `data.js` — the same JSON wrapped as `window.MM_DATA = ...`. It is a fallback so `index.html` also renders when opened directly from disk (`file://` blocks `fetch` of local JSON).
- `build-dashboard.ps1` — regenerates `data.json` and `data.js`.
- `vercel.json` — static config with no-cache headers for the data files.

## Regenerate the data

From the repository root (works with Windows PowerShell 5.1 and PowerShell 7):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File dashboard/build-dashboard.ps1
```

The script reads:

- `git log`, `git branch`, `git rev-parse` (read-only) for commits, per-day activity, types and branches
- `docs/test-results/integration-results.json` for the integration run (test names, pass state, hook host, OS, timestamp)
- `docs/test-results/unit-tests.txt` if present (a saved `dotnet test` output); otherwise the previous `data.json` value (baseline: 98 passed, 0 failed) is kept
- `docs/loops/ralph-log.md` and `docs/loops/gauntlet-log.md` if present (`## Round N` headings with `Gap:`, `Fix:`, `Tests:`, `Commit:` lines); missing files keep the previous values
- `src/**/*.cs` for the C# line count
- `dist/MouseMaster.exe` for the executable size

To refresh the unit-test number after a test run:

```powershell
dotnet test tests/MouseMaster.Tests/MouseMaster.Tests.csproj > docs/test-results/unit-tests.txt
powershell -NoProfile -ExecutionPolicy Bypass -File dashboard/build-dashboard.ps1
```

## Preview locally

- Open `dashboard/index.html` in a browser (it uses `data.js` as a fallback), or
- Serve the folder so `data.json` is fetched live:

```powershell
npx serve dashboard
```

Then open the printed localhost URL.

## Deploy to Vercel later (not done yet)

The dashboard is a plain static site rooted at `dashboard/`, so no framework preset or build command is needed.

```powershell
npm i -g vercel
cd dashboard
vercel
vercel --prod
```

Vercel serves `index.html`, `data.json`, `data.js` and `vercel.json` as static files. After each data refresh, commit and redeploy with `vercel --prod`.

## Current status notes

- The repository has no remote yet (`gh auth status` is not logged in), so the dashboard is local only.
- Feature chips are honest: 6 features are verified by automated tests or by watching the running app; 6 are implemented but need a real mouse or a real Windows session (physical side buttons, raw buttons 6+, tilt wheel, tray menu, hotkey press, macro recording, start with Windows, elevated windows). See `docs/manual-test-checklist.md`.
