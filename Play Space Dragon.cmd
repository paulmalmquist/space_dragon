@echo off
rem Opens Space Dragon Story. Add -All for the separate scenes. Builds and changes nothing.
title Space Dragon
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\play\menu.ps1" %*
if errorlevel 1 pause
