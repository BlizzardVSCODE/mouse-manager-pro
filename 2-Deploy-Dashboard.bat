@echo off
title Deploy the Mouse Manager Pro dashboard
cd /d "%~dp0"
echo Deploying the project dashboard to Vercel.
echo The first time, a browser window opens and asks you to sign in to Vercel.
echo Approve it in the browser, then come back to this window.
echo.
npx vercel deploy dashboard --prod
if errorlevel 1 (
  echo.
  echo ERROR. The deploy did not finish. Check the lines above and try again.
) else (
  echo.
  echo DONE. The dashboard link is printed above.
)
echo.
pause
