# Project dashboard

Static page with no backend and no secrets. Files: `index.html`, `data.json`, `data.js`, `build-dashboard.ps1`.

Regenerate the data from git, tests and loop logs:

    powershell -NoProfile -ExecutionPolicy Bypass -File dashboard/build-dashboard.ps1

Deploy to Vercel (one command, from the repository root; log in once with `vercel login` if asked):

    npx vercel deploy dashboard --prod

The dashboard is live at https://mouse-manager-pro-dashboard.vercel.app (Vercel project `mouse-manager-pro-dashboard`, deployed on 2026-12-27).
