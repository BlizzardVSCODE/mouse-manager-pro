# Project dashboard

Static page with no backend and no secrets. Files: `index.html`, `data.json`, `data.js`, `build-dashboard.ps1`.

Regenerate the data from git, tests and loop logs:

    powershell -NoProfile -ExecutionPolicy Bypass -File dashboard/build-dashboard.ps1

Deploy to Vercel (one command, from the repository root; log in once with `vercel login` if asked):

    npx vercel deploy dashboard --prod

The dashboard was NOT deployed in this round.
