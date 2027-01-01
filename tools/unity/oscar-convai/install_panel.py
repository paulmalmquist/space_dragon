"""Add the private developer voice panel beside a compatible Windows player.

Copy the player into a new directory called Play first. The original player,
its runtime files, credentials and Unity settings are never modified here.
"""
import argparse
from pathlib import Path
import shutil
import sys


HERE = Path(__file__).resolve().parent
FILES = ("panel.py", "broker.py", "convai_http.py", "create.py", "questions.json")


def install(folder):
    folder = folder.resolve()
    player = folder / "Play"
    voice = folder / "Voice"
    launcher = folder / "Oscar - Convai.cmd"
    python = Path(sys.executable).with_name("pythonw.exe")
    for item in (player / "SpaceDragonStory.exe", player / "OscarSpeech.exe", python):
        if not item.is_file():
            raise FileNotFoundError(item)
    if launcher.exists() or voice.exists():
        raise FileExistsError("Use a fresh folder with a Play directory.")
    voice.mkdir()
    for name in FILES:
        shutil.copyfile(HERE / name, voice / name)
    shutil.copyfile(HERE.parents[2] / "docs/story/oscar/character.json", voice / "character.json")
    with launcher.open("x", encoding="ascii", newline="\r\n") as target:
        target.write('@echo off\nsetlocal\ncd /d "%~dp0"\n')
        target.write(f'start "" "{python}" -E -s -B "%~dp0Voice\\panel.py"\n')


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    install(parser.parse_args().folder)
