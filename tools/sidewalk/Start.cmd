@echo off
setlocal
cd /d "%~dp0Play"
set "SD_TOWN_MAP=v001"
start "" "SpaceDragonStory.exe" -townDrive -sidewalk play -screen-fullscreen 0 -screen-width 1366 -screen-height 768
endlocal
