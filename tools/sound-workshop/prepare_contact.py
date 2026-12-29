"""Design the First Contact opening's recorded room, yard, footsteps, block, pod landing and approach (SD-187).

Same method, file format and checks as prepare_combat.py (which this reuses), from the originals in
assets/source/audio/open-contact/raw (and two from the Town Drive set), into Unity's Resources/ContactSound.
Every file is mono, as ContactSound reads it. Names match ContactSound.RecordedNames; the signal, the pod
opening, the scan and the first note stay the opening's own score. Each footstep stays under 0.22 seconds,
because ContactSound skips a step while the last one still plays.

    python3 tools/sound-workshop/prepare_contact.py [--check] [--only <id>] [--preview <wav>]
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import prepare_combat as base  # noqa: E402

base.RAW = os.path.join(base.ROOT, "assets", "source", "audio", "open-contact", "raw")
base.OUT = os.path.join(base.ROOT, "unity", "SpaceDragon", "Assets", "SpaceDragon", "Runtime", "Resources", "ContactSound")
base.RECEIPT = os.path.join(base.ROOT, "assets", "source", "audio", "open-contact", "cues.json")
D = "../../open-drive/raw/"
base.RECIPE = [
    {"id": "room-loop", "ch": 1, "len": 5.0, "loop": .8, "rms": -33.0,
     "why": "The living room's quiet: a fridge-like electrical hum and the yard heard faintly through the walls.",
     "layers": [
         {"src": "oga-electronic-device-loop.flac", "len": 1.74, "af": "lowpass=f=700", "gain": -8, "fade": [.3, .3]},
         {"src": "oga-electronic-device-loop.flac", "len": 1.74, "af": "lowpass=f=700", "gain": -8, "delay": 1.45, "fade": [.3, .3]},
         {"src": "oga-electronic-device-loop.flac", "len": 1.74, "af": "lowpass=f=700", "gain": -8, "delay": 2.9, "fade": [.3, .3]},
         {"src": "oga-electronic-device-loop.flac", "len": 1.74, "af": "lowpass=f=700", "gain": -8, "delay": 4.35, "fade": [.3, .3]},
         {"src": "oga-amb-morning.ogg", "at": 20.0, "len": 5.8, "af": "lowpass=f=1200", "gain": -6}]},
    {"id": "yard-loop", "ch": 1, "len": 8.0, "loop": 1.2, "rms": -26.0,
     "why": "The back yard in the afternoon: birds in the trees and a soft breeze.",
     "layers": [
         {"src": "oga-amb-morning.ogg", "at": 2.0, "len": 9.2, "af": "highpass=f=120"},
         {"src": "oga-amb-outside-1.ogg", "at": 4.0, "len": 9.2, "gain": -8, "af": "lowpass=f=2500"}]},
    {"id": "impact", "ch": 1, "len": 2.1, "attack": .001, "release": .9,
     "why": "The pod lands in the yard: a deep thump through the ground and a hard metal knock.",
     "layers": [
         {"src": "oga-muffled-distant-explosion.wav", "len": 2.1},
         {"src": "oga-crash-collision.ogg", "len": .58, "rate": .7, "gain": -6, "af": "lowpass=f=5000"}]},
    {"id": "near", "ch": 1, "len": 1.2, "attack": .25, "release": .5,
     "why": "Close to the pod: its hum swells as you walk up.",
     "layers": [
         {"src": "oga-7-space-sounds.mp3", "at": 4.0, "len": 1.2, "af": "lowpass=f=3000"},
         {"src": "oga-electronic-device-loop.flac", "len": 1.2, "rate": .7, "gain": -10}]},
    {"id": "floor", "ch": 1, "len": .2, "attack": .001, "release": .08,
     "why": "A step on the house's tile floor.",
     "layers": [
         {"src": D + "oga-different-steps--stone01.ogg", "at": .03, "len": .2},
         {"src": D + "oga-different-steps--wood03.ogg", "at": .01, "len": .15, "gain": -12, "af": "lowpass=f=900"}]},
    {"id": "grass", "ch": 1, "len": .21, "attack": .001, "release": .09,
     "why": "A step on the yard's grass.",
     "layers": [
         {"src": "oga-grass-step-l.flac", "len": .21}]},
    {"id": "block", "ch": 1, "len": .35, "attack": .001, "release": .15,
     "why": "A toy block set down on another; the game raises the pitch for each shape.",
     "layers": [
         {"src": "oga-wooden-dice-2.flac", "len": .32}]},
]

if __name__ == "__main__":
    base.main()
