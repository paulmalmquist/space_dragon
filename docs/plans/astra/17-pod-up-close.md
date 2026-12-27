# Prompt 17: the close look at the pod, on the Lenovo

**Tracking:** SD-165 · written December 27, 2026 · the Lenovo, **Local** · start from `build/together`

**Paste:** `Read docs/plans/astra/17-pod-up-close.md on build/together and do it.`

Paul asked to "extend the scene of discovering the box and do some exposition there." In The Hum, after "Everybody stay together" and before Dad lifts the fence, the family now takes three close looks at the pod and works out what they can before anybody touches it. The cloud wrote the scene, the lines and the checks outside Unity; this is the Unity half. All rules from [this folder's README](README.md#rules-every-prompt-shares) hold. The standards are **HUM-13** in the [master list](../MASTER_LIST.md#g1--chapter-one-the-hum).

## What's ready

- **The scene:** `UpClose()` in `Runtime/Story/StoryNight.Yard.cs`, run at the end of scene 2 (`WalkOut`). Same 11 scenes, same saves: a resume at scene 2 plays it whole. Three presses ("look"), each with its own camera, and each finishes by itself (8 s for the first, with Maria's "Go on. Take a closer look." at 6 s; 4.5 s after that).
- **What the player learns, in order:** the shape from the screen glows in the seam that faces them (Luke, then Dad, then Lyla's "Why?"); it's warm, asleep and hurt (Maria, Luna, then a flicker); it hums the screen's tune and seems to be asking for something (Luke asks if it's from the rocket, Dad says no); and Dad's guess that whoever sent it wasn't looking for them: "We were just the closest." Maria closes it: "Well. We're here now."
- **Lines:** 13 new ones plus Lyla's "Why?" again, in `StoryData/lines.txt` and `tools/story/cfg/lines.json`. The [voice workshop](../../../tools/story/voice-workshop/README.md) speaks them on GitHub with the same Kokoro voices and adds them to `sounds.snd`. The workshop's run 52149945761 added all 14 takes; 13 of 14 were heard word for word ("No, bud" came back as "No, but").
- **Checks outside Unity:** `tools/unity/walk-meter` (26 tests, including 5 in `UpCloseTests.cs`; with voices the look runs 37.6 s, idle 52.3 s) and `tools/unity/chapter-tests` (8). The offline film's scripted presses went from 11 to 14 before the map and 15 to 18 by goodnight.

## Do

1. **Pull and confirm the voices.** `git log -1 -- unity/SpaceDragon/StoryData/sounds.snd` should name the voice workshop. Read `tools/story/voice-workshop/heard.md`: any line marked `!` came out unclear. Say so in the receipt; don't rewrite lines yourself.
2. **Play it in the Editor**, from scene 2 (`-storyBeat 2`), once pressing and once touching nothing. Use `-storyPeek` while you play, not only the snapshot switches.
3. **Look at the seam sign.** `SeamSign` (Landing + (-0.36, 0.52, -0.34)) is a guess made without a picture. In the first look it must sit on the pod's surface on the family's side, in front of the fence panel, and read as the same ring-and-curve shape as on the screen. If it's inside the pod, behind the fence or floating, move that one constant and say by how much.
4. **Check the six views.** Look one frames the seam, look two the family's faces lit from the pod, look three the pod between Lyla and Dad, then close-ups of Dad and Mom, then all five from the side for the 2.2 s pause before the fence. Nobody's body may block the lens, and nothing may clip. Keep the pause: with a shorter one the walk meter measured Dad's next step sliding 2.005 cm, over its 2 cm limit. Fix only the eye and aim numbers in `UpClose()`.
5. **Measure.** Run the Story EditMode tests and `-storyAuto 1` with `-storyFilm 12 -storyFrom 20 -storyUntil 80`. From `cues.txt`, record when `m04` and `p03` play (HUM-13 wants 30 to 50 s between them with voices), any `jump` outside a cut, and the longest stretch without a line.
6. **Film.** Record The Hum with the [clip tool](../../../tools/clip/README.md) and push it to `lenovo/results` under `docs/reports/clips`. No cloud build for this alone: it waits in the [queue](../quality-loop.md#waiting-for-next-cloud-build) for the next milestone.
7. Write the receipt in `docs/reports/2026-12-27-pod-up-close/README.md` with the commit, the timings, the sign's position and the clip link. Update HUM-13 in the master list. If it plays from "Everybody stay together" to the fence with every line voiced, say so in one line: that's what tells Paul there's something new to watch.

## Don't

- Don't add new lore, lines or speakers. The lines Paul hasn't approved are marked PROPOSED in the [storybook](../../story/storybook/CH01_THE_HUM.md); he decides on them.
- Don't let anyone touch the pod before Dad lifts the fence: touching it is what starts the suits.
- Don't add a scene index or a save checkpoint. The chapter's 11 scenes and the Day 2 handoff stay as they are.
- Don't change the house, the dragon or the family's likeness.
