"""Design the Town Drive's recorded car, door, belt, engine, road and footstep sounds (SD-187).

Same method, file format and checks as prepare_combat.py (which this reuses), from the CC0 originals in
assets/source/audio/open-drive/raw (and two from Luke's Playground set), into Unity's Resources/TownDriveSound.
Every file is mono. Names match TownDriveDepartureSound and TownDriveRoadSound; a sound with no file keeps
its code-made version. The palm breeze and the driving air come from the Dogfight's credited wind recording
(Flixberry Entertainment, CC BY 4.0), which Paul's licensed-assets rule allows; its credit is in the README.
The road loops keep the loudness the game's mix was tuned for (the code-made layers' RMS).

    python3 tools/sound-workshop/prepare_drive.py [--check] [--only <id>] [--preview <wav>]
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import prepare_combat as base  # noqa: E402

base.RAW = os.path.join(base.ROOT, "assets", "source", "audio", "open-drive", "raw")
base.OUT = os.path.join(base.ROOT, "unity", "SpaceDragon", "Assets", "SpaceDragon", "TownDrive", "Runtime", "Resources", "TownDriveSound")
base.RECEIPT = os.path.join(base.ROOT, "assets", "source", "audio", "open-drive", "cues.json")
P = "../../open-play/raw/"
base.RECIPE = [
    # --- Walking to the van. The game varies each step's pitch and level itself.
    {"id": "step-tile", "ch": 1, "len": .3, "attack": .001, "release": .1, "peak": .8,
     "why": "A step on the hall's tile floor: a hard heel on stone.",
     "layers": [
         {"src": "oga-different-steps--stone01.ogg", "at": .03, "len": .27},
         {"src": "oga-different-steps--wood03.ogg", "at": .01, "len": .2, "gain": -12, "af": "lowpass=f=900"}]},
    {"id": "step-path", "ch": 1, "len": .33, "attack": .001, "release": .12, "peak": .7,
     "why": "A step on the front path: a shoe on concrete with a little grit.",
     "layers": [
         {"src": P + "oga-footsteps-0-3.ogg", "len": .3},
         {"src": "oga-different-steps--gravel.ogg", "at": .01, "len": .25, "gain": -10}]},
    # --- Doors and the belt.
    {"id": "door-latch", "ch": 1, "len": .45, "attack": .001, "release": .2, "peak": .48,
     "why": "A door handle pulled and the latch letting go.",
     "layers": [
         {"src": "oga-cardoorsfx-opening.wav", "at": .07, "len": .45}]},
    {"id": "door-close", "ch": 1, "len": .55, "attack": .001, "release": .25, "peak": .8,
     "why": "A car door shutting: a solid thump and the latch catching.",
     "layers": [
         {"src": "oga-cardoorsfx-closing.wav", "at": .07, "len": .55}]},
    {"id": "belt", "ch": 1, "len": .5, "attack": .003, "release": .12, "peak": .6,
     "why": "The seat belt pulled across and clicked home.",
     "layers": [
         {"src": P + "oga-rpg-sound-pack--cloth.wav", "at": .02, "len": .28, "rate": 1.15, "gain": -2},
         {"src": P + "oga-rpg-sound-pack--metal-small2.wav", "len": .2, "rate": 1.35, "delay": .3},
         {"src": P + "oga-mechanical-sounds-1.wav", "at": .06, "len": .12, "rate": 1.5, "delay": .3, "gain": -6}]},
    {"id": "engine-start", "ch": 1, "len": 1.5, "attack": .01, "release": .45, "peak": .48,
     "why": "The minivan starting: the starter turning over and the engine catching to idle.",
     "layers": [
         {"src": "oga-car-engine-start-01-a.wav", "at": .05, "len": 1.5}]},
    # --- Road loops. The game sets each one's pitch and level from speed, load and the closed cabin.
    {"id": "motor-loop", "ch": 1, "len": 1.6, "loop": .3, "rms": -17.7,
     "why": "The engine at idle; the game raises its pitch up to about three times with the revs.",
     "layers": [
         {"src": "oga-enginemechanic-loop.flac", "len": 1.9, "rate": .8, "af": "lowpass=f=3200"}]},
    {"id": "breeze-loop", "ch": 1, "len": 6.0, "loop": 1.0, "rms": -26.6,
     "why": "The palm breeze outside the van: a steady stretch of real wind, softened so it sits behind the steps and the guide.",
     "layers": [
         {"src": "../../open-flight/raw/oga-strong-wind.mp3", "at": 11.0, "len": 7.0, "af": "highpass=f=90,lowpass=f=2600"}]},
    {"id": "air-loop", "ch": 1, "len": 4.0, "loop": .7, "rms": -23.2,
     "why": "Overlapping wind recordings keep the air steady. Speed and cabin position set the level.",
     "layers": [
         {"src": "../../open-flight/raw/oga-strong-wind.mp3", "at": start, "len": 4.7, "af": "highpass=f=120,lowpass=f=3200"}
         for start in (20.6, 6.0, 12.5)]},
    {"id": "tires-loop", "ch": 1, "len": 4.0, "loop": .6, "rms": -20.1,
     "why": "Tyres rolling on asphalt. Offset three stretches of road noise so a passing car cannot pulse on every repeat.",
     "layers": [
         {"src": "oga-high-traffic-road-sounds.ogg", "at": start, "len": 4.6, "af": "highpass=f=135,lowpass=f=2200"}
         for start in (18.6, 4.5, 43.1)]},
    {"id": "passing-loop", "ch": 1, "len": 4.0, "loop": .6, "rms": -18.0,
     "why": "One car going by on the street, steady so the game can move and filter it as the car passes.",
     "layers": [
         {"src": "oga-high-traffic-road-sounds.ogg", "at": 38.0, "len": 4.6, "af": "highpass=f=70,lowpass=f=6000"},
         {"src": "oga-racing-car-engine-sound-loops-4.wav", "len": .66, "rate": .7, "gain": -14, "fade": [.03, .03]},
         {"src": "oga-racing-car-engine-sound-loops-4.wav", "len": .66, "rate": .7, "gain": -14, "fade": [.03, .03], "delay": .6},
         {"src": "oga-racing-car-engine-sound-loops-4.wav", "len": .66, "rate": .7, "gain": -14, "fade": [.03, .03], "delay": 1.2},
         {"src": "oga-racing-car-engine-sound-loops-4.wav", "len": .66, "rate": .7, "gain": -14, "fade": [.03, .03], "delay": 1.8},
         {"src": "oga-racing-car-engine-sound-loops-4.wav", "len": .66, "rate": .7, "gain": -14, "fade": [.03, .03], "delay": 2.4},
         {"src": "oga-racing-car-engine-sound-loops-4.wav", "len": .66, "rate": .7, "gain": -14, "fade": [.03, .03], "delay": 3.0},
         {"src": "oga-racing-car-engine-sound-loops-4.wav", "len": .66, "rate": .7, "gain": -14, "fade": [.03, .03], "delay": 3.6},
         {"src": "oga-racing-car-engine-sound-loops-4.wav", "len": .66, "rate": .7, "gain": -14, "fade": [.03, .03], "delay": 4.2}]},
]

if __name__ == "__main__":
    base.main()
