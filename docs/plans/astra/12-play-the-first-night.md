# 12 · Play the first night on the Lenovo

**SD-156** · [the decision](../../decisions/2026-12-25-just-make-the-game.md) · [how the chapter is built](../../engineering/THE_HUM.md) · [the rules every prompt shares](README.md#rules-every-prompt-shares)

On December 25 Paul asked for the game itself, not practice rooms. Chapter one, "The Hum", now plays from the title to bed in the real engine. It was made on a computer with no graphics card and no speakers, so nobody has heard it, and nobody knows how fast it runs. The Lenovo can answer both.

## Goal

Paul can double-click one thing, play the first night with sound, and not hit a problem you could have found first.

## 1. Play the copy that's already there

`C:\Projects\sd-phase0\artifacts\first-night\SpaceDragon.exe`. `HOW-TO-TEST.md` beside it has the controls.

1. Let it play itself once: `SpaceDragon.exe -storyAuto 1`. Record the screen and the sound at real speed.
2. Play it yourself with the keyboard, with none of those switches. Try the wrong thing too: press nothing, press everything, steer into the ground, pause in the middle of a line, close it and come back.
3. If a controller is plugged in, play it once with that.

## 2. Build it fresh

Get the newest `build/together`, then run `tools/unity/run.ps1 -Action windows`. The build copies the chapter's files in by itself. Play it again. It should match the first copy. If it doesn't open on the family in the living room, something is missing from the build, so say what the player log shows.

## What to bring back

| Look for | How |
| --- | --- |
| **Speed** | `story-notes.txt` appears beside the game, with frame rate and the slowest frame every two seconds. Which scenes fall under 60 at full screen? Measure without the recorder running |
| **Sound** | Do the voices play, come out clearly and match the mouths? Is the music too loud under the talking? Does anything click, or cut off? Level numbers from the recording help, and so does running a speech recognizer over it |
| **Hands** | Holding to lift the fence and raise the shield, steering the flight, pointing at the sparkly part. Does each one answer straight away? |
| **Look** | Anything that flickers, pops, floats, clips or is too dark. Give the scene and the second |

Write it in `docs/reports/2026-12-25-lenovo/first-night.md` on `lenovo/results`, and push after each part, not at the end. Claude reads that branch and fixes what's there.

## Limits

- **Report problems in `Runtime/Story` and `StoryData` instead of changing them.** Claude is working in both. If the fresh build doesn't compile, fix that and say what you changed.
- Recordings, `story-notes.txt` and hardware details stay on the laptop.
- A program playing isn't a playtest. If Paul or the kids play, keep what they say on the laptop, and write down only what to fix.
