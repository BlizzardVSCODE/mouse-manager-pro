@echo off
title Push Mouse Manager Pro to GitHub
cd /d "%~dp0"
echo Pushing Mouse Manager Pro to GitHub (BlizzardVSCODE/mouse-manager-pro).
echo A browser window may open. Sign in as BlizzardVSCODE and click Authorize.
echo.
git push -u origin main
if errorlevel 1 goto fail
echo.
git push origin --all
if errorlevel 1 goto fail
echo.
echo DONE. All branches are on GitHub now.
goto end
:fail
echo.
echo ERROR. The push did not work. Sign in to GitHub on this PC first:
echo   - open GitHub Desktop, or
echo   - read docs\PUSH-FOR-BEGINNERS.md and follow the 3 steps.
:end
echo.
pause
