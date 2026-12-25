@echo off
rem Every finished Windows game, in one menu. Builds and changes nothing.
title Space Dragon
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\play\menu.ps1" %*
if errorlevel 1 pause
