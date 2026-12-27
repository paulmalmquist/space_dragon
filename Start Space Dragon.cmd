@echo off
setlocal
if /i "%~1"=="--browser" goto browser
title Space Dragon - Town Journey
echo Space Dragon - building the Unity Windows player
echo Keep the Unity Editor closed during the build. The first asset import may take a while.
echo.
pushd "%~dp0"
if errorlevel 1 (
    echo Could not open the repository folder. Start this file from a local checkout.
    pause
    exit /b 1
)
powershell.exe -NoLogo -NoProfile -ExecutionPolicy RemoteSigned -File ".\tools\unity\run-town-journey.ps1" %*
set "result=%errorlevel%"
popd
if "%result%"=="0" exit /b 0
echo.
echo Town Journey could not complete. Check the message above and any log path it gives.
echo Close the project and Town Drive player before retrying.
echo A first build needs the pinned Unity Editor activated in Unity Hub and the Git LFS assets.
pause
exit /b %result%

:browser
cd /d "%~dp0"
if not exist "node_modules\vite" (
  echo Preparing the browser comparison and Idea notebook...
  call npm.cmd ci
  if errorlevel 1 (
    echo Setup failed. Keep this window open and share the error with your agent.
    pause
    exit /b 1
  )
)
call npm.cmd run start
if errorlevel 1 pause
