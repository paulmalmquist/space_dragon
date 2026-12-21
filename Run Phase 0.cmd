@echo off
setlocal
pushd "%~dp0" || exit /b 1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "tools\phase0\run-windows.ps1" %*
set "rc=%ERRORLEVEL%"
if not "%rc%"=="0" (
  echo Some checks did not run. See the console and artifacts\phase-0-review\Logs.
  pause
) else (
  if exist "artifacts\phase-0-review\index.html" start "" "artifacts\phase-0-review\index.html"
)
popd
exit /b %rc%
