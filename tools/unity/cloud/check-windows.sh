#!/usr/bin/env bash
# Offline inputs staged by GitHub before either Windows submission.
set -euo pipefail
git lfs pull --include='unity/SpaceDragon/Assets/SpaceDragon/TownDrive/**,unity/SpaceDragon/Assets/SpaceDragon/Dogfight/**'
python3 -B tools/unity/cloud/check_windows.py
node tools/unity/prepare-oscar-dragon.mjs --verify
node tools/unity/prepare-oscar-mechanical.mjs --verify
node tools/unity/prepare-dogfight-audio-v002.mjs --verify
