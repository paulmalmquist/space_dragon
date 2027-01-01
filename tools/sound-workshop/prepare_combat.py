"""Design the Dogfight combat set (SD-187) from the downloaded recordings.

Each cue is one or more layers cut from the untouched originals in assets/source/audio/open-combat/raw
(or their plain Ogg listening copies, for originals Git keeps in LFS), shifted in pitch, filtered,
placed in time and stereo, summed, shaped and levelled. The recipe below is the single source of
truth: what was cut, from where, and why.

Writes one small file per cue into Unity's Resources (unity/.../Dogfight/Resources/DogfightCombat):
a 12-byte header ("SDC1", rate, channels) and 16-bit PCM, read by CombatSoundRules.Decode. These are
not WAV, so Git keeps them as ordinary files any machine can check out. Also writes a receipt with
every number, and a preview WAV of all cues in a row (not committed) for listening.

    python3 tools/sound-workshop/prepare_combat.py            # cues, receipt and preview
    python3 tools/sound-workshop/prepare_combat.py --check    # rebuild in memory, compare with the files
    python3 tools/sound-workshop/prepare_combat.py --only laser-left --preview /tmp/laser.wav

Needs FFmpeg and NumPy.
"""
import argparse
import hashlib
import json
import os
import struct
import subprocess
import sys
import wave

import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
RAW = os.path.join(ROOT, "assets", "source", "audio", "open-combat", "raw")
OUT = os.path.join(ROOT, "unity", "SpaceDragon", "Assets", "SpaceDragon", "Dogfight", "Resources", "DogfightCombat")
RECEIPT = os.path.join(ROOT, "assets", "source", "audio", "open-combat", "cues.json")
RATE = 48000
MAGIC = 0x31434453  # "SDC1", CombatSoundRules.Magic
PEAK = .5            # CombatSoundRules.PreparedPeak
LOOP_RMS_DB = -19.0  # the flight loops' loudness (prepare.py)
# A rebuild may differ from the committed file by a rounding step where FFmpeg's decoders differ.
CHECK_TOLERANCE = 2

# Layer keys: src (file in raw, or listen/ copy), at (seconds into the source), len (seconds),
# rate (pitch: 1.0 unchanged, 0.8 a little over a third lower, slower), af (FFmpeg filters after the pitch),
# gain (dB), delay (seconds into the cue), pan (-1 left .. 1 right; stereo cues only), rev (play backwards).
# Cue keys: id, ch (1 or 2), len (seconds), loop (crossfade seconds) or attack/release, layers, why.
RECIPE = [
    # --- Lasers: rapid single bolts (the long beam is gone). Twin cannons alternate left and right. ---
    {"id": "laser-left", "ch": 2, "len": .24, "attack": .001, "release": .09,
     "why": "A bright snap over a falling zap with a short low body, from the left wing. Under a quarter second so rapid fire stays clean.",
     "layers": [
         {"src": "oga-sci-fi-sounds--laserSmall_003.ogg", "len": .24, "af": "highpass=f=90", "pan": -.35},
         {"src": "oga-sci-fi-sounds--laserSmall_001.ogg", "len": .1, "af": "highpass=f=1500", "gain": -8, "pan": -.5, "fade": [.001, .05]},
         {"src": "oga-sci-fi-sounds--laserLarge_002.ogg", "len": .14, "rate": .82, "af": "lowpass=f=2400", "gain": -10, "pan": -.25, "fade": [.002, .08]}]},
    {"id": "laser-right", "ch": 2, "len": .24, "attack": .001, "release": .09,
     "why": "The same cannon from the right wing, from a different body take and a little higher, so a pair never sounds copied.",
     "layers": [
         {"src": "oga-sci-fi-sounds--laserSmall_003.ogg", "len": .24, "rate": 1.03, "af": "highpass=f=90", "pan": .35},
         {"src": "oga-sci-fi-sounds--laserSmall_001.ogg", "len": .1, "rate": .97, "af": "highpass=f=1500", "gain": -8, "pan": .5, "fade": [.001, .05]},
         {"src": "oga-sci-fi-sounds--laserLarge_004.ogg", "len": .14, "rate": .82, "af": "lowpass=f=2400", "gain": -10, "pan": .25, "fade": [.002, .08]}]},
    {"id": "laser-impact", "ch": 1, "len": .32, "attack": .001, "release": .16,
     "why": "A bolt striking hull plate: a short metal knock with an electric sizzle on top.",
     "layers": [
         {"src": "oga-sci-fi-sounds--impactMetal_004.ogg", "len": .32},
         {"src": "oga-electricity-game-sound-pack-5.wav", "len": .3, "af": "highpass=f=1800", "gain": -9, "fade": [.001, .2]}]},
    {"id": "shield-impact", "ch": 1, "len": .5, "attack": .001, "release": .25,
     "why": "A bolt splashing on an enemy shield: a glassy ring and a soft pulse, so the player hears that the shot didn't get through.",
     "layers": [
         {"src": "oga-10-impactshield-blocks--impact.2.ogg", "at": .14, "len": .5},
         {"src": "oga-sci-fi-sounds--forceField_002.ogg", "at": .02, "len": .45, "rate": 1.3, "gain": -7}]},
    # --- Maria's shield, heard from inside the dragon. ---
    {"id": "shield-up", "ch": 2, "len": 1.3, "attack": .01, "release": .45,
     "why": "Maria raises the shield: an electric power-up swelling into a deep force-field pulse.",
     "layers": [
         {"src": "oga-electricity-game-sound-pack-7.wav", "len": 1.3, "pan": -.15},
         {"src": "oga-sci-fi-sounds--forceField_000.ogg", "len": .95, "delay": .3, "gain": -3, "pan": .15},
         {"src": "oga-space-ship-shield-sounds--space_shield_sounds_-_4.wav", "len": 1.3, "gain": -6}]},
    {"id": "shield-hum-loop", "ch": 2, "len": 4.0, "loop": .6,
     "why": "The shield while it holds: a steady energy hum with a faint crackle, wider than the dragon's engine so it reads as a field around you.",
     "layers": [
         {"src": "oga-seamless-energy-emission-loop.ogg", "at": .3, "len": 4.6, "pan": -.25},
         {"src": "oga-seamless-energy-emission-loop.ogg", "at": .9, "len": 4.6, "rate": 1.01, "gain": -2, "pan": .25},
         {"src": "oga-sci-fi-sounds--spaceEngineLow_002.ogg", "at": .2, "len": 4.6, "af": "lowpass=f=400", "gain": -12},
         {"src": "oga-seamless-energy-emission-loop.ogg", "at": 1.5, "len": 4.6, "af": "bandpass=f=900:width_type=o:w=2", "gain": -4},
         {"src": "oga-electricity-game-sound-pack-11.wav", "len": 4.6, "af": "highpass=f=2500", "gain": -10}]},
    {"id": "shield-hit", "ch": 1, "len": .6, "attack": .001, "release": .3,
     "why": "An enemy shot landing on Maria's shield: a bright electric crack and a short pulse, not a hull hit.",
     "layers": [
         {"src": "oga-electricity-game-sound-pack-9.wav", "at": .04, "len": .6, "af": "highpass=f=120"},
         {"src": "oga-electricity-game-sound-pack-4.wav", "len": .28},
         {"src": "oga-sci-fi-sounds--forceField_003.ogg", "at": .02, "len": .5, "rate": 1.15, "gain": -8}]},
    {"id": "shield-down", "ch": 1, "len": 1.5, "attack": .005, "release": .5,
     "why": "The shield fails: power winding down with a falling force-field groan.",
     "layers": [
         {"src": "oga-electricity-game-sound-pack-6.wav", "len": 1.5},
         {"src": "oga-machine-shutting-down.ogg", "at": .12, "len": 1.4, "gain": 10},
         {"src": "oga-sci-fi-sounds--forceField_001.ogg", "len": .95, "rate": .7, "gain": -6}]},
    # --- Countermeasures. ---
    {"id": "countermeasure", "ch": 2, "len": 1.2, "attack": .001, "release": .4,
     "why": "Three flares leaving the hull, left, right and centre, a tenth of a second apart: each a launcher knock and a short ignition burst, then one hiss.",
     "layers": [
         {"src": "oga-sci-fi-sounds--impactMetal_000.ogg", "len": .2, "pan": -.4},
         {"src": "oga-flare-ignition.flac", "at": .3, "len": .45, "rate": 1.08, "pan": -.4, "fade": [.004, .3]},
         {"src": "oga-sci-fi-sounds--impactMetal_000.ogg", "len": .2, "rate": 1.06, "gain": -1, "delay": .1, "pan": .4},
         {"src": "oga-flare-ignition.flac", "at": .3, "len": .45, "delay": .1, "pan": .4, "fade": [.004, .3]},
         {"src": "oga-sci-fi-sounds--impactMetal_000.ogg", "len": .2, "rate": .94, "gain": -1, "delay": .2},
         {"src": "oga-flare-ignition.flac", "at": .3, "len": .45, "rate": .93, "delay": .2, "fade": [.004, .3]},
         {"src": "oga-steam-release-sounds--steam_hisses_-_Marker_#2.wav", "len": .8, "delay": .25, "gain": -2, "fade": [.05, .5]}]},
    # --- Repair puzzles. ---
    {"id": "repair-click", "ch": 1, "len": .22, "attack": .001, "release": .08,
     "why": "One right move in a repair: a small ratchet click with a tight interface tick.",
     "layers": [
         {"src": "oga-mechanical-sounds-7.wav", "at": .085, "len": .22},
         {"src": "oga-interface-sounds--click_003.ogg", "len": .05, "gain": -5}]},
    {"id": "repair-wrong", "ch": 1, "len": .45, "attack": .001, "release": .2,
     "why": "A wrong move: a dull, lower clank and a soft low buzz; no harsh error beep, because nothing is lost.",
     "layers": [
         {"src": "oga-mechanical-sounds-1.wav", "at": .06, "len": .45, "rate": .85},
         {"src": "oga-interface-sounds--error_006.ogg", "at": .01, "len": .3, "gain": -6}]},
    {"id": "repair-done", "ch": 1, "len": 1.0, "attack": .001, "release": .45,
     "why": "The part is fixed: a solid latch, a connector seating and a rising confirmation.",
     "layers": [
         # The plug-in take is musical. Let the ratchet and connector seat before the two notes.
         {"src": "oga-mechanical-sounds-7.wav", "at": .092, "len": .182, "rate": 1.11, "gain": 8, "fade": [.003, .037]},
         {"src": "oga-mechanical-sounds-1.wav", "at": .15, "len": .205, "delay": .14, "rate": .86, "fade": [.004, .05]},
         {"src": "oga-mechanical-sounds-3.wav", "at": .065, "len": .20, "delay": .18, "gain": 14, "fade": [.002, .055]},
         {"src": "oga-sfx-plug-in-plug-out--Plug-in.wav", "len": .44, "delay": .344, "gain": -12, "fade": [.006, .10]},
         {"src": "oga-interface-sounds--confirmation_002.ogg", "len": .43, "delay": .445, "gain": -19, "fade": [.045, .14]}]},
    # --- Warnings. ---
    {"id": "missile-warning", "ch": 1, "len": .24, "attack": .001, "release": .06,
     "why": "One chirp of the missile warning, two quick tones; the game repeats it faster as the missile closes.",
     "layers": [
         {"src": "oga-50-cc0-sci-fi-sfx--beep_01.ogg", "at": .015, "len": .14, "fade": [.001, .03]},
         {"src": "oga-50-cc0-sci-fi-sfx--beep_03.ogg", "at": .005, "len": .14, "delay": .085, "rate": 1.19, "gain": -1, "fade": [.001, .05]}]},
    {"id": "swarm-tick", "ch": 1, "len": .08, "attack": .0005, "release": .04,
     "why": "The swarm clock while someone is outside: a short, dry tick that speeds up.",
     "layers": [
         {"src": "oga-interface-sounds--tick_002.ogg", "len": .03},
         {"src": "oga-interface-sounds--click_005.ogg", "len": .02, "gain": -8}]},
    # --- The flyer outside. ---
    {"id": "flyer-thrust-loop", "ch": 2, "len": 3.0, "loop": .5,
     "why": "The flyer's suit jets: a close, tight thruster roar, two takes left and right so it feels worn on the back.",
     "layers": [
         {"src": "oga-sci-fi-sounds--thrusterFire_002.ogg", "at": 1.2, "len": 3.5, "pan": -.2},
         {"src": "oga-sci-fi-sounds--thrusterFire_004.ogg", "at": 1.4, "len": 3.5, "gain": -3, "pan": .2},
         {"src": "oga-thruster.ogg", "at": 1.0, "len": 3.5, "af": "lowpass=f=6000", "gain": -6}]},
    {"id": "flyer-dash", "ch": 2, "len": .7, "attack": .001, "release": .3,
     "why": "A dodge: a sharp jet burst that dies away quickly.",
     "layers": [
         {"src": "oga-boost-or-launch-or-thruster-sound-ef.mp3", "len": .34},
         {"src": "oga-sci-fi-sounds--thrusterFire_000.ogg", "at": 1.14, "len": .6, "gain": -4, "fade": [.005, .35]}]},
    # --- Inside the dragon and hyperspace. ---
    {"id": "cabin-tone-loop", "ch": 2, "len": 8.0, "loop": 1.0,
     "why": "Room tone inside the dragon: a deep ship rumble and a faint machine hum, two stretches of one recording for width.",
     "layers": [
         {"src": "oga-underwater-or-space-engine-rumble.ogg", "at": 20, "len": 9, "af": "lowpass=f=900", "pan": -.3},
         {"src": "oga-underwater-or-space-engine-rumble.ogg", "at": 47, "len": 9, "af": "lowpass=f=900", "gain": -1, "pan": .3},
         {"src": "oga-50-cc0-sci-fi-sfx--loop_machine_02.ogg", "len": 3.2, "af": "lowpass=f=2500", "gain": -10},
         {"src": "oga-50-cc0-sci-fi-sfx--loop_machine_02.ogg", "len": 3.2, "af": "lowpass=f=2500", "gain": -10, "delay": 3.1},
         {"src": "oga-50-cc0-sci-fi-sfx--loop_machine_02.ogg", "len": 3.2, "af": "lowpass=f=2500", "gain": -10, "delay": 6.2}]},
    {"id": "hyperspace-spool", "ch": 2, "len": 2.4, "attack": .6, "release": .3,
     "why": "Hyperspace spooling up: a deep warp-engine build with a rising electric charge.",
     "layers": [
         {"src": "oga-warp-engine-engage-sound.wav", "at": .6, "len": 2.4},
         {"src": "oga-electricity-game-sound-pack-2.wav", "at": .2, "len": 2.4, "gain": -8}]},
    {"id": "hyperspace-jump", "ch": 2, "len": 2.2, "attack": .002, "release": .9,
     "why": "The jump: a deep boom and a falling rush as the stars stretch.",
     "layers": [
         {"src": "oga-sci-fi-sounds--lowFrequency_explosion_000.ogg", "at": .05, "len": 1.6},
         {"src": "oga-space-sound-effects--warpout.ogg", "at": .9, "len": 2.2, "gain": -2},
         {"src": "oga-warp-engine-engage-sound.wav", "at": 4.2, "len": 2.2, "gain": -4}]},
    # --- Added for the full dogfight plan (DOGFIGHT_PLAN.md): laser heat, the flyer's repulsor, the lock tone. ---
    {"id": "laser-overheat", "ch": 2, "len": 1.0, "attack": .002, "release": .45,
     "why": "The wing cannons lock from heat: a sharp vent hiss over a sagging power drop.",
     "layers": [
         # Stagger the two wing vents. Keep only the low part of the falling shield sound underneath.
         {"src": "oga-steam-release-sounds--steam_hisses_-_Marker_#2.wav", "at": .015, "len": .74, "rate": 1.38,
          "pan": -.44, "af": "lowpass=f=6800", "fade": [.003, .15]},
         {"src": "oga-steam-release-sounds--steam_hisses_-_Marker_#2.wav", "at": .01, "len": .85, "rate": .81,
          "delay": .145, "pan": .44, "gain": -1, "af": "lowpass=f=5600", "fade": [.004, .12]},
         {"src": "oga-electricity-game-sound-pack-6.wav", "len": .9, "rate": 1.4, "gain": -20,
          "af": "lowpass=f=420", "fade": [.015, .2]}]},
    {"id": "repulsor-blast", "ch": 2, "len": .55, "attack": .001, "release": .25,
     "why": "The flyer's palm blast: a deep pulse with a short bright crack, heavier than a laser bolt and lighter than a missile.",
     "layers": [
         {"src": "oga-sci-fi-sounds--forceField_000.ogg", "at": .02, "len": .5, "rate": 1.2},
         {"src": "oga-sci-fi-sounds--laserLarge_002.ogg", "len": .4, "rate": .72, "gain": -4},
         {"src": "oga-boost-or-launch-or-thruster-sound-ef.mp3", "len": .3, "gain": -8}]},
    {"id": "missile-lock", "ch": 1, "len": .16, "attack": .001, "release": .05,
     "why": "One step of an enemy lock building on the dragon; the game plays it three times, each higher, before the missile warning.",
     "layers": [
         {"src": "oga-50-cc0-sci-fi-sfx--beep_03.ogg", "at": .005, "len": .14, "fade": [.001, .05]}]},
    # --- Cockpit warnings and lock tones (SD-187). DogfightAudio plays the warnings on its one alarm voice,
    # so each ends before its repeat: incoming 0.48 s, hull 0.78 s, critical 2.4 s. A small panel speaker
    # (band-limited, two close reflections) puts them inside the cockpit rather than on a menu.
    {"id": "cockpit-caution", "ch": 1, "len": .62, "attack": .001, "release": .22,
     "why": "One master caution: a clean two-note fall from the panel speaker, heard once.",
     "layers": [
         {"src": "../../open-cockpit/raw/oga-interface-sounds--question_002.ogg", "len": .3, "af": "highpass=f=320,lowpass=f=6500,aecho=0.8:0.5:7|13:0.22|0.12"},
         {"src": "../../open-cockpit/raw/oga-interface-sounds--question_004.ogg", "len": .33, "delay": .17, "gain": -1, "af": "highpass=f=320,lowpass=f=6500,aecho=0.8:0.5:7|13:0.22|0.12"}]},
    {"id": "cockpit-critical", "ch": 1, "len": .95, "attack": .001, "release": .3,
     "why": "A system is critical: two low firm strikes over a soft alarm tone, every 2.4 seconds.",
     "layers": [
         {"src": "../../open-cockpit/raw/oga-interface-sounds--question_004.ogg", "len": .33, "rate": .89, "af": "highpass=f=320,lowpass=f=6500,aecho=0.8:0.5:7|13:0.22|0.12"},
         {"src": "../../open-cockpit/raw/oga-interface-sounds--question_004.ogg", "len": .33, "rate": .89, "delay": .3, "af": "highpass=f=320,lowpass=f=6500,aecho=0.8:0.5:7|13:0.22|0.12"},
         {"src": "../../open-cockpit/raw/oga-alarm-1.ogg", "len": .9, "gain": -10, "af": "highpass=f=250,lowpass=f=3000"}]},
    {"id": "cockpit-incoming", "ch": 1, "len": .36, "attack": .001, "release": .08,
     "why": "A missile is inbound: a bright, fast double pip that repeats every 0.48 seconds and cuts through the fight.",
     "layers": [
         {"src": "../../open-cockpit/raw/oga-interface-sounds--glass_002.ogg", "len": .12, "af": "highpass=f=320,lowpass=f=6500,aecho=0.8:0.5:7|13:0.22|0.12"},
         {"src": "../../open-cockpit/raw/oga-interface-sounds--glass_002.ogg", "len": .12, "delay": .14, "af": "highpass=f=320,lowpass=f=6500,aecho=0.8:0.5:7|13:0.22|0.12"},
         {"src": "../../open-cockpit/raw/oga-50-cc0-sci-fi-sfx--beep_03.ogg", "at": .01, "len": .2, "gain": -12, "af": "highpass=f=600"}]},
    {"id": "cockpit-hull", "ch": 1, "len": .6, "attack": .002, "release": .12,
     "why": "Hull emergency: a low rising warble with an edge, every 0.78 seconds, unlike any other warning.",
     "layers": [
         {"src": "../../open-cockpit/raw/oga-alarm-2.wav", "len": .58, "rate": .62, "af": "lowpass=f=4000"},
         {"src": "../../open-cockpit/raw/oga-interface-sounds--error_003.ogg", "len": .5, "gain": -6, "af": "highpass=f=320,lowpass=f=6500,aecho=0.8:0.5:7|13:0.22|0.12"}]},
    {"id": "lock-tone", "ch": 1, "len": .16, "attack": .001, "release": .06,
     "why": "The targeting starts to track: one short, soft tick from the panel.",
     "layers": [
         {"src": "../../open-cockpit/raw/oga-interface-sounds--pluck_001.ogg", "len": .1, "af": "highpass=f=320,lowpass=f=6500,aecho=0.8:0.5:7|13:0.22|0.12"},
         {"src": "../../open-cockpit/raw/oga-interface-sounds--glass_003.ogg", "at": .025, "len": .1, "gain": -10, "af": "highpass=f=320,lowpass=f=6500,aecho=0.8:0.5:7|13:0.22|0.12"}]},
    {"id": "lock-confirmed", "ch": 1, "len": .36, "attack": .001, "release": .14,
     "why": "The lock is made: a rising pair that says it's ready to fire.",
     "layers": [
         {"src": "../../open-cockpit/raw/oga-interface-sounds--confirmation_004.ogg", "at": .015, "len": .34, "af": "highpass=f=320,lowpass=f=6500,aecho=0.8:0.5:7|13:0.22|0.12"},
         {"src": "../../open-cockpit/raw/oga-interface-sounds--glass_002.ogg", "len": .12, "rate": 1.33, "delay": .16, "gain": -8, "af": "highpass=f=320,lowpass=f=6500,aecho=0.8:0.5:7|13:0.22|0.12"}]},
    # --- Enemy arrivals (SD-187): each role announces itself once as it enters, in its own way.
    {"id": "arrive-fighter", "ch": 2, "len": 1.1, "attack": .05, "release": .5,
     "why": "A fighter streaks in: a small engine passing from left to right with a rush of air.",
     "layers": [
         {"src": "../../open-cockpit/raw/oga-sci-fi-sounds--spaceEngineSmall_000.ogg", "at": .5, "len": .7, "rate": 1.3, "pan": -.6, "fade": [.25, .3]},
         {"src": "../../open-cockpit/raw/oga-sci-fi-sounds--spaceEngineSmall_000.ogg", "at": 1.4, "len": .8, "rate": 1.18, "pan": .6, "delay": .3, "fade": [.2, .45]},
         {"src": "../../open-play/raw/oga-swishes-sound-pack--swish-9.wav", "len": .25, "rate": .8, "delay": .22, "gain": -4}]},
    {"id": "arrive-racer", "ch": 2, "len": .9, "attack": .02, "release": .4,
     "why": "A racer darts in: a high, whining spin-up and a quick zip.",
     "layers": [
         {"src": "../../open-cockpit/raw/oga-sci-fi-sounds--engineCircular_000.ogg", "at": .2, "len": .8, "rate": 1.45, "af": "highpass=f=400", "fade": [.15, .35]},
         {"src": "../../open-cockpit/raw/oga-sci-fi-sounds--spaceEngineSmall_000.ogg", "at": 2, "len": .8, "rate": 1.9, "af": "highpass=f=300", "gain": -2, "fade": [.2, .35]},
         {"src": "../../open-cockpit/raw/oga-60-cc0-sci-fi-sfx--sfx_07c.ogg", "len": .22, "delay": .12, "gain": -11, "pan": .3}]},
    {"id": "arrive-grappler", "ch": 2, "len": 1.2, "attack": .005, "release": .45,
     "why": "A grappler closes: a magnetic hum swelling, then a heavy clamp locking into place.",
     "layers": [
         {"src": "../../open-cockpit/raw/oga-sci-fi-sounds--forceField_002.ogg", "len": .96, "rate": .7, "fade": [.3, .25]},
         {"src": "../../open-cockpit/raw/oga-sci-fi-sounds--impactMetal_002.ogg", "len": .45, "rate": .78, "delay": .55},
         {"src": "../../open-cockpit/raw/oga-60-cc0-sci-fi-sfx--sfx_15b.ogg", "at": .04, "len": .4, "delay": .52, "gain": -6}]},
    {"id": "arrive-gunship", "ch": 2, "len": 1.8, "attack": .1, "release": .8,
     "why": "A gunship looms: a slow, heavy engine rising out of a deep boom.",
     "layers": [
         {"src": "../../open-cockpit/raw/oga-warp-engine-engage-sound.wav", "at": .3, "len": 1.8, "rate": .85, "fade": [.3, .6]},
         {"src": "../../open-cockpit/raw/oga-sci-fi-sounds--lowFrequency_explosion_000.ogg", "len": 1.5, "rate": .8, "gain": -4},
         {"src": "../../open-cockpit/raw/oga-sci-fi-sounds--spaceEngineLarge_000.ogg", "at": 1, "len": 1.6, "rate": .7, "gain": -8, "delay": .2, "fade": [.4, .6], "pan": .2}]},
]


def sha256(data):
    return hashlib.sha256(data).hexdigest()


def source_path(name):
    path = os.path.join(RAW, name)
    if os.path.exists(path) and open(path, "rb").read(7) != b"version":  # not an LFS pointer
        return path
    # A name may reach into another set ("../../open-cockpit/raw/x.wav"); its listening copy sits beside it.
    listen = os.path.join(os.path.dirname(path), "listen", os.path.splitext(os.path.basename(name))[0] + ".ogg")
    if os.path.exists(listen):
        return listen
    raise SystemExit(f"{name}: neither the original nor its listening copy is here")


def decode(layer):
    path = source_path(layer["src"])
    rate = layer.get("rate", 1.0)
    chain = []
    if rate != 1.0:
        chain.append(f"asetrate={int(RATE * rate)},aresample={RATE}:resampler=soxr")
    if layer.get("af"):
        chain.append(layer["af"])
    if layer.get("rev"):
        chain.append("areverse")
    # Read len*rate seconds of the original so that, after the pitch change, the layer lasts len.
    command = ["ffmpeg", "-v", "error", "-ss", str(layer.get("at", 0)), "-t", str(layer["len"] * rate), "-i", path,
               "-af", ",".join([f"aresample={RATE}:resampler=soxr"] + chain), "-ac", "1", "-ar", str(RATE), "-f", "f64le", "-"]
    data = np.frombuffer(subprocess.run(command, capture_output=True, check=True).stdout, dtype=np.float64).copy()
    data -= data.mean() if len(data) else 0
    return data, path


def fades(n, attack, release):
    envelope = np.ones(n)
    a = max(1, int(attack * RATE)); r = max(1, int(release * RATE))
    envelope[:a] = np.sin(np.linspace(0, np.pi / 2, a)) ** 2
    envelope[-r:] *= np.cos(np.linspace(0, np.pi / 2, r)) ** 2
    envelope[-1] = 0
    return envelope


def rms_db(x):
    return 20 * np.log10(np.sqrt(np.mean(np.square(x))) + 1e-12)


def render(cue):
    """Build the cue and return int16 interleaved PCM plus the float samples for measuring."""
    channels = cue.get("ch", 1)
    length = int(cue["len"] * RATE)
    loop = cue.get("loop")
    fade = int(loop * RATE) if loop else 0
    mix = np.zeros((length + fade, channels))
    used = []
    for layer in cue["layers"]:
        data, path = decode(layer)
        start = int(layer.get("delay", 0) * RATE)
        data = data[:max(0, length + fade - start)]
        if layer.get("fade"):
            data = data * fades(len(data), *layer["fade"])
        gain = 10 ** (layer.get("gain", 0) / 20)
        if channels == 2:
            angle = (layer.get("pan", 0) + 1) * np.pi / 4
            mix[start:start + len(data), 0] += data * gain * np.cos(angle) * np.sqrt(2)
            mix[start:start + len(data), 1] += data * gain * np.sin(angle) * np.sqrt(2)
        else:
            mix[start:start + len(data), 0] += data * gain
        used.append({k: v for k, v in layer.items()} | {"read_from": os.path.relpath(path, ROOT).replace(os.sep, "/")})
    if loop:
        x = ((np.arange(fade) + .5) / fade)[:, None]
        out = mix[:length].copy()
        out[:fade] = mix[length:length + fade] * np.cos(x * np.pi / 2) + mix[:fade] * np.sin(x * np.pi / 2)
        mix = out
        # "rms" sets a loop's own loudness where the game's mix expects one (the Town Drive's road layers).
        gain = 10 ** ((cue.get("rms", LOOP_RMS_DB) - rms_db(mix)) / 20)
        gain = min(gain, PEAK / max(1e-9, np.abs(mix).max()))
    else:
        mix = mix * fades(length, cue.get("attack", .002), cue.get("release", .05))[:, None]
        gain = cue.get("peak", PEAK) / max(1e-9, np.abs(mix).max())
    mix = mix * gain
    pcm = np.round(np.clip(mix, -1, 1) * 32767).astype("<i2")
    return pcm, used


def file_bytes(pcm):
    return struct.pack("<iihh", MAGIC, RATE, pcm.shape[1], 0) + pcm.reshape(-1).tobytes()


def measure(pcm, loop):
    x = pcm.astype(np.float64) / 32767
    mono = x.mean(axis=1)
    window = RATE // 20
    blocks = [rms_db(mono[i:i + window]) for i in range(0, max(1, len(mono) - window), window)]
    result = {"seconds": round(len(x) / RATE, 4), "channels": x.shape[1], "peak": round(float(np.abs(x).max()), 4),
              "rms_db": round(float(rms_db(mono)), 2), "loudest_50ms_db": round(float(max(blocks)), 2)}
    # Where the energy sits: share below 250 Hz, 250 Hz to 4 kHz, above 4 kHz.
    spectrum = np.abs(np.fft.rfft(mono)) ** 2
    freqs = np.fft.rfftfreq(len(mono), 1 / RATE)
    total = spectrum.sum() + 1e-12
    result["energy_low_mid_high"] = [round(float(spectrum[freqs < 250].sum() / total), 3),
                                     round(float(spectrum[(freqs >= 250) & (freqs < 4000)].sum() / total), 3),
                                     round(float(spectrum[freqs >= 4000].sum() / total), 3)]
    onset = np.argmax(np.abs(mono) > .1 * np.abs(mono).max())
    result["onset_ms"] = round(1000 * onset / RATE, 1)
    if loop:
        result["seam_step"] = round(float(np.abs(x[0] - x[-1]).max()), 5)
        result["seam_level_jump_db"] = round(float(abs(rms_db(mono[-RATE // 4:]) - rms_db(mono[:RATE // 4]))), 2)
    return result


def write_preview(path, pcms):
    gap = np.zeros((RATE // 2, 2), dtype="<i2")
    parts = []
    for pcm in pcms:
        stereo = pcm if pcm.shape[1] == 2 else np.repeat(pcm, 2, axis=1)
        parts += [stereo, gap]
    data = np.concatenate(parts) if parts else gap
    with wave.open(path, "wb") as writer:
        writer.setnchannels(2); writer.setsampwidth(2); writer.setframerate(RATE); writer.writeframes(data.tobytes())


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--check", action="store_true")
    parser.add_argument("--only", action="append")
    parser.add_argument("--preview", default=os.path.join("/tmp", "combat-preview.wav"))
    args = parser.parse_args()
    version = subprocess.run(["ffmpeg", "-version"], capture_output=True, text=True).stdout.splitlines()[0]
    os.makedirs(OUT, exist_ok=True)
    cues, mismatches, pcms = [], [], []
    for cue in RECIPE:
        if args.only and cue["id"] not in args.only:
            continue
        pcm, used = render(cue)
        data = file_bytes(pcm); target = os.path.join(OUT, cue["id"] + ".bytes")
        if args.check:
            if not os.path.exists(target):
                mismatches.append(cue["id"] + " (missing)")
            else:
                old = np.frombuffer(open(target, "rb").read()[12:], dtype="<i2").astype(int)
                new = pcm.reshape(-1).astype(int)
                if len(old) != len(new) or np.abs(old - new).max() > CHECK_TOLERANCE:
                    mismatches.append(cue["id"])
        elif not args.only:
            open(target, "wb").write(data)
        pcms.append(pcm)
        cues.append({"id": cue["id"], "file": cue["id"] + ".bytes", "sha256": sha256(data), "bytes": len(data),
                     "loop": bool(cue.get("loop")), "why": cue["why"], "layers": used,
                     "measured": measure(pcm, bool(cue.get("loop")))})
    if args.check:
        if mismatches:
            raise SystemExit("Rebuilt cues differ from the files: " + ", ".join(mismatches))
        print("All", len(cues), "combat cues rebuild within", CHECK_TOLERANCE, "steps"); return
    write_preview(args.preview, pcms)
    if not args.only:
        json.dump({"made_with": version, "rate": RATE, "peak": PEAK, "loop_rms_db": LOOP_RMS_DB, "cues": cues},
                  open(RECEIPT, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    for cue in cues:
        print(f"{cue['id']:20s} {cue['bytes']:8d}  {cue['measured']}")
    print("preview:", args.preview)


if __name__ == "__main__":
    sys.exit(main())
