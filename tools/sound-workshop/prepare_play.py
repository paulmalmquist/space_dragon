"""Design the recorded cues for Luke's Playground and Luke's Arena (SD-187), in place of their code-made beeps.

Same method, file format and checks as prepare_combat.py (which this reuses), from the CC0 originals in
assets/source/audio/open-play/raw, into Unity's Resources/PlaygroundSound. A cue may have takes
("land", "land-2", "land-3"); the game rotates them. Every cue name matches a sound in PlaygroundGame or ArenaGame.

    python3 tools/sound-workshop/prepare_play.py [--check] [--only <id>] [--preview <wav>]
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import prepare_combat as base  # noqa: E402

base.RAW = os.path.join(base.ROOT, "assets", "source", "audio", "open-play", "raw")
base.OUT = os.path.join(base.ROOT, "unity", "SpaceDragon", "Assets", "SpaceDragon", "Playground", "Runtime", "Resources", "PlaygroundSound")
base.RECEIPT = os.path.join(base.ROOT, "assets", "source", "audio", "open-play", "cues.json")
base.RECIPE = [
 {
  "id": "jump",
  "ch": 1,
  "len": 0.3,
  "attack": 0.002,
  "release": 0.12,
  "why": "Luke jumps: the suit's fabric moving and a quick swish of air; three takes that rotate.",
  "layers": [
   {
    "src": "oga-rpg-sound-pack--cloth.wav",
    "at": 0.02,
    "len": 0.3,
    "rate": 1.0
   },
   {
    "src": "oga-swishes-sound-pack--swish-3.wav",
    "at": 0.02,
    "len": 0.2,
    "delay": 0.03,
    "gain": -3
   }
  ]
 },
 {
  "id": "jump-2",
  "ch": 1,
  "len": 0.3,
  "attack": 0.002,
  "release": 0.12,
  "why": "Luke jumps: the suit's fabric moving and a quick swish of air; three takes that rotate.",
  "layers": [
   {
    "src": "oga-rpg-sound-pack--cloth-heavy.wav",
    "at": 0.02,
    "len": 0.3,
    "rate": 1.05
   },
   {
    "src": "oga-swishes-sound-pack--swish-5.wav",
    "at": 0.02,
    "len": 0.2,
    "delay": 0.03,
    "gain": -3
   }
  ]
 },
 {
  "id": "jump-3",
  "ch": 1,
  "len": 0.3,
  "attack": 0.002,
  "release": 0.12,
  "why": "Luke jumps: the suit's fabric moving and a quick swish of air; three takes that rotate.",
  "layers": [
   {
    "src": "oga-rpg-sound-pack--cloth.wav",
    "at": 0.02,
    "len": 0.3,
    "rate": 1.1
   },
   {
    "src": "oga-swishes-sound-pack--swish-7.wav",
    "at": 0.02,
    "len": 0.2,
    "delay": 0.03,
    "gain": -3
   }
  ]
 },
 {
  "id": "land",
  "ch": 1,
  "len": 0.4,
  "attack": 0.001,
  "release": 0.15,
  "why": "Luke lands: a real footstep on hard ground over a soft, low body thud; louder landings are louder in the game. Three takes.",
  "layers": [
   {
    "src": "oga-footsteps-0-3.ogg",
    "len": 0.33
   },
   {
    "src": "oga-jump-landing-1.wav",
    "at": 0.12,
    "len": 0.35,
    "gain": -9,
    "af": "lowpass=f=1200"
   }
  ]
 },
 {
  "id": "land-2",
  "ch": 1,
  "len": 0.4,
  "attack": 0.001,
  "release": 0.15,
  "why": "Luke lands: a real footstep on hard ground over a soft, low body thud; louder landings are louder in the game. Three takes.",
  "layers": [
   {
    "src": "oga-footsteps-0-4.ogg",
    "len": 0.33
   },
   {
    "src": "oga-jump-landing-2.wav",
    "at": 0.12,
    "len": 0.35,
    "gain": -9,
    "af": "lowpass=f=1200"
   }
  ]
 },
 {
  "id": "land-3",
  "ch": 1,
  "len": 0.4,
  "attack": 0.001,
  "release": 0.15,
  "why": "Luke lands: a real footstep on hard ground over a soft, low body thud; louder landings are louder in the game. Three takes.",
  "layers": [
   {
    "src": "oga-footsteps-0-6.ogg",
    "len": 0.33
   },
   {
    "src": "oga-jump-landing-3.wav",
    "at": 0.12,
    "len": 0.35,
    "gain": -9,
    "af": "lowpass=f=1200"
   }
  ]
 },
 {
  "id": "tether",
  "ch": 1,
  "len": 0.32,
  "attack": 0.001,
  "release": 0.12,
  "why": "The web line catches: a fast whip snap, a sticky blob and a small latch click.",
  "layers": [
   {
    "src": "oga-swishes-sound-pack--swish-11.wav",
    "len": 0.1,
    "rate": 1.5
   },
   {
    "src": "oga-rpg-sound-pack--bubble2.wav",
    "at": 0.06,
    "len": 0.3,
    "rate": 1.3,
    "gain": -8,
    "delay": 0.03
   },
   {
    "src": "oga-rpg-sound-pack--interface1.wav",
    "at": 0.03,
    "len": 0.12,
    "gain": -6,
    "delay": 0.05
   }
  ]
 },
 {
  "id": "spark",
  "ch": 1,
  "len": 0.9,
  "attack": 0.001,
  "release": 0.5,
  "why": "A spark picked up: a bright real bell with a coin glint.",
  "layers": [
   {
    "src": "oga-bell-dingschimes-1.wav",
    "at": 0.03,
    "len": 0.9
   },
   {
    "src": "oga-rpg-sound-pack--coin3.wav",
    "len": 0.26,
    "gain": -12
   }
  ]
 },
 {
  "id": "finish",
  "ch": 1,
  "len": 1.8,
  "attack": 0.001,
  "release": 0.7,
  "why": "The course finished: three real bell strikes climbing.",
  "layers": [
   {
    "src": "oga-bell-dingschimes-4.wav",
    "at": 0.02,
    "len": 1.8
   },
   {
    "src": "oga-bell-dingschimes-2.wav",
    "at": 0.07,
    "len": 1.6,
    "rate": 1.12,
    "delay": 0.14,
    "gain": -1
   },
   {
    "src": "oga-bell-dingschimes-1.wav",
    "at": 0.03,
    "len": 1.4,
    "rate": 1.26,
    "delay": 0.28
   }
  ]
 },
 {
  "id": "star",
  "ch": 1,
  "len": 1.6,
  "attack": 0.001,
  "release": 0.7,
  "why": "A new star: the bright bell climbing an octave in three strikes, with a shimmer.",
  "layers": [
   {
    "src": "oga-bell-dingschimes-1.wav",
    "at": 0.03,
    "len": 1.4
   },
   {
    "src": "oga-bell-dingschimes-1.wav",
    "at": 0.03,
    "len": 1.4,
    "rate": 1.26,
    "delay": 0.11
   },
   {
    "src": "oga-bell-dingschimes-1.wav",
    "at": 0.03,
    "len": 1.3,
    "rate": 1.5,
    "delay": 0.22
   },
   {
    "src": "oga-rpg-sound-pack--magic1.wav",
    "at": 0.05,
    "len": 0.8,
    "gain": -12,
    "delay": 0.1
   }
  ]
 },
 {
  "id": "wave",
  "ch": 1,
  "len": 1.4,
  "attack": 0.001,
  "release": 0.6,
  "why": "A new wave: a low bell answered a fifth higher.",
  "layers": [
   {
    "src": "oga-bell-dingschimes-3.wav",
    "at": 0.05,
    "len": 1.3
   },
   {
    "src": "oga-bell-dingschimes-3.wav",
    "at": 0.05,
    "len": 1.2,
    "rate": 1.5,
    "delay": 0.17,
    "gain": -2
   }
  ]
 },
 {
  "id": "hang",
  "ch": 1,
  "len": 0.5,
  "attack": 0.001,
  "release": 0.25,
  "why": "Hanging from the anchor: a small metal ring and a creak of the line.",
  "layers": [
   {
    "src": "oga-rpg-sound-pack--metal-small2.wav",
    "len": 0.33
   },
   {
    "src": "oga-rpg-sound-pack--swing2.wav",
    "len": 0.17,
    "rate": 0.8,
    "gain": -6
   }
  ]
 },
 {
  "id": "stun",
  "ch": 1,
  "len": 1.3,
  "attack": 0.001,
  "release": 0.6,
  "why": "Dad's stun: two bell strikes 172 ms apart, an octave apart, with a soft shimmer (from the Arena 03 study).",
  "layers": [
   {
    "src": "oga-bell-dingschimes-2.wav",
    "at": 0.07,
    "len": 1.2
   },
   {
    "src": "oga-bell-dingschimes-2.wav",
    "at": 0.07,
    "len": 1.1,
    "rate": 2.0,
    "delay": 0.172,
    "gain": -2
   },
   {
    "src": "oga-rpg-sound-pack--magic1.wav",
    "at": 0.05,
    "len": 0.8,
    "gain": -14,
    "delay": 0.05
   }
  ]
 },
 {
  "id": "pounce",
  "ch": 1,
  "len": 0.6,
  "attack": 0.002,
  "release": 0.18,
  "why": "A robot pounces: a servo whirr, an air swish and its feet hitting.",
  "layers": [
   {
    "src": "oga-mechanical-sounds-4.wav",
    "at": 0.1,
    "len": 0.45
   },
   {
    "src": "oga-swishes-sound-pack--swish-3.wav",
    "at": 0.02,
    "len": 0.14,
    "rate": 0.8,
    "gain": -4,
    "delay": 0.12
   },
   {
    "src": "oga-jump-landing-2.wav",
    "at": 0.12,
    "len": 0.3,
    "gain": -8,
    "delay": 0.28
   }
  ]
 },
 {
  "id": "impact",
  "ch": 1,
  "len": 0.5,
  "attack": 0.001,
  "release": 0.2,
  "why": "A robot hits something: a metal clank on a body thud.",
  "layers": [
   {
    "src": "oga-jump-landing-3.wav",
    "at": 0.12,
    "len": 0.45,
    "gain": -4
   },
   {
    "src": "oga-mechanical-sounds-1.wav",
    "at": 0.06,
    "len": 0.4
   }
  ]
 },
 {
  "id": "boop",
  "ch": 1,
  "len": 0.8,
  "attack": 0.002,
  "release": 0.35,
  "why": "A robot freed: a soft pop of its shell, a bubble and a friendly bell.",
  "layers": [
   {
    "src": "../../open-combat/raw/oga-sci-fi-sounds--forceField_000.ogg",
    "at": 0.02,
    "len": 0.35,
    "rate": 1.6,
    "gain": -4
   },
   {
    "src": "oga-rpg-sound-pack--bubble2.wav",
    "at": 0.06,
    "len": 0.35
   },
   {
    "src": "oga-bell-dingschimes-4.wav",
    "at": 0.02,
    "len": 0.7,
    "rate": 1.33,
    "gain": -8,
    "delay": 0.12
   }
  ]
 },
 {
  "id": "hit",
  "ch": 1,
  "len": 0.35,
  "attack": 0.001,
  "release": 0.15,
  "why": "Luke is bumped (nothing is lost): a soft padded thump and a suit rustle.",
  "layers": [
   {
    "src": "oga-rpg-sound-pack--cloth-heavy.wav",
    "at": 0.02,
    "len": 0.3
   },
   {
    "src": "oga-jump-landing-2.wav",
    "at": 0.12,
    "len": 0.3,
    "rate": 1.3,
    "gain": -6
   }
  ]
 },
 {
  "id": "alert",
  "ch": 1,
  "len": 0.4,
  "attack": 0.003,
  "release": 0.15,
  "why": "A robot spots Luke: a short electronic chirp.",
  "layers": [
   {
    "src": "oga-angry-robot-bird.wav",
    "at": 0.2,
    "len": 0.4,
    "gain": -2
   },
   {
    "src": "oga-rpg-sound-pack--interface3.wav",
    "at": 0.12,
    "len": 0.12,
    "gain": -10
   }
  ]
 },
 {
  "id": "windup",
  "ch": 1,
  "len": 0.95,
  "attack": 0.02,
  "release": 0.2,
  "why": "A robot winds up: a rising servo squeeze and a rattle.",
  "layers": [
   {
    "src": "oga-quick-drill-fix.flac",
    "at": 0.02,
    "len": 0.7,
    "rate": 0.7,
    "af": "lowpass=f=9000"
   },
   {
    "src": "oga-mechanical-sounds-6.wav",
    "at": 0.02,
    "len": 0.75,
    "gain": -6,
    "delay": 0.15
   }
  ]
 },
 {
  "id": "caught",
  "ch": 1,
  "len": 0.6,
  "attack": 0.002,
  "release": 0.3,
  "why": "Caught in the light: a soft low tone and a falling bell; back to hiding, nothing lost.",
  "layers": [
   {
    "src": "oga-rpg-sound-pack--interface6.wav",
    "at": 0.01,
    "len": 0.3
   },
   {
    "src": "oga-bell-dingschimes-3.wav",
    "at": 0.05,
    "len": 0.55,
    "rate": 0.8,
    "gain": -4,
    "delay": 0.06
   }
  ]
 },
 {
  "id": "toss",
  "ch": 1,
  "len": 0.6,
  "attack": 0.005,
  "release": 0.25,
  "why": "Dad's Rocket Toss: a rush of air and a thruster burst.",
  "layers": [
   {
    "src": "oga-air-whoosh.wav",
    "at": 1.0,
    "len": 0.6
   },
   {
    "src": "oga-swishes-sound-pack--swish-9.wav",
    "at": 0.02,
    "len": 0.18,
    "rate": 0.8,
    "gain": -4
   },
   {
    "src": "../../open-combat/raw/oga-sci-fi-sounds--thrusterFire_000.ogg",
    "at": 1.14,
    "len": 0.5,
    "gain": -8,
    "fade": [
     0.005,
     0.3
    ]
   }
  ]
 },
 {
  "id": "dive",
  "ch": 1,
  "len": 0.45,
  "attack": 0.004,
  "release": 0.2,
  "why": "A dive: a falling swish of air.",
  "layers": [
   {
    "src": "oga-swishes-sound-pack--swish-1.wav",
    "at": 0.02,
    "len": 0.12,
    "rate": 0.7
   },
   {
    "src": "oga-air-whoosh.wav",
    "at": 1.2,
    "len": 0.4,
    "rate": 0.85,
    "gain": -3
   }
  ]
 }
]

if __name__ == "__main__":
    sys.exit(base.main())
