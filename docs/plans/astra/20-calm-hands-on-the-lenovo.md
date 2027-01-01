# Prompt 20: calm hands in The Hum, on the Lenovo

**Tracking:** HUM-14 · written December 28, 2026 · the Lenovo, **Local** · start from `build/together`

**Paste:** `Read docs/plans/astra/20-calm-hands-on-the-lenovo.md on build/together and do it.`

Paul watched the ORBIT First Contact film and said the family was "spazzing their arms out". The cloud found why and fixed it outside Unity; this is the Unity half. Run it after prompts 18 and 19, in the same thread. All rules from [this folder's README](README.md#rules-every-prompt-shares) hold. No cloud build: the December budget is spent.

The code word for this change is **NOVA**. Check the corner of the screen before you film.

**Update, December 28.** Your SKYLIGHT comparison found the blocks 15 to 33 cm ahead of Lyla's hand and gaps between held hands. Both are fixed outside Unity in **ECLIPSE**, which includes NOVA. **GRAVITY** includes both and adds heels that lift. **PENDULUM** includes all three, and the girls walk with their arms down. Build that one, do the steps below, and then [the ECLIPSE steps](#eclipse-blocks-held-hands-faces-and-three-looks).

## What was wrong

Whenever the scene guides a hand (Lyla reaching for and stacking a block, Luke and Lyla pointing, hands held on the walk out, Dad gripping the fence, everyone letting go), `StoryRig.Limb` blended from the recording to the target in about a fifth of a second, however far the hand had to go. Hands flew out at up to 4.9 m/s at 60 fps and 8.8 m/s at 240 fps, then dropped back just as fast. ORBIT (`a471c25`) and ECHO (`e8cb95c`) both show it, most clearly while Lyla builds the tower in the countdown.

## What changed

- `StoryRig.Calm` moves a guided hand the way a person's does: it speeds up, tops out at 1.6 m/s for a grown-up (less for a child) and slows down to arrive. A place that moves slowly, like a held hand or the fence, is followed without falling behind. When the hand gets back to the recording, the arm hands back over 0.15 s, elbow included.
- Lyla carries each block for 0.42 to 0.85 s, depending on how far it goes, instead of 0.42 s. The rest after it is shorter by as much, so each countdown number still takes as long.
- Switch: `StoryMoves.CalmHands`, on. `SpaceDragon.exe -storyOldMotion hands` brings back the old hands.

**Measured outside Unity** (`tools/unity/walk-meter/run.sh`, 28 of 28 pass): the fastest guided hand in the whole chapter went from 4.9 to 2.26 m/s at 60 fps (Dad lifting the fence, which moves that fast). Nothing jumps more than 1.62 cm at 240 fps. The new checks are `HandsDontFlingOut` and `TheOldHandsFlewOut`.

## Do

1. Pull `build/together`, run the Story EditMode tests and rebuild The Hum for Windows. All must pass.
2. Play scene 1 (`-storyBeat 1`) and watch Lyla build the tower. Each block must travel in her hand, with no gap between hand and block, and land on the tower when the number is said. If the block leaves her hand, say at which block and by how much; don't change the timing yourself.
3. Play scenes 2 and 3 and watch the held hands on the walk out and Dad's hands on the fence. Hands must stay on each other and on the fence edge while it rises.
4. Film The Hum with the [clip tool](../../../tools/clip/README.md), once as built and once with `-storyOldMotion hands`, and make one side by side of the countdown (about 2 to 18 s). Push both to `lenovo/results` under `docs/reports/clips`.
5. If arms still look busy, look at Luke in the countdown: he plays `m.excited`, a talking-with-hands recording, for the whole countdown and shouts every number. Say so in the receipt with a time. The fix is the cloud's to make: calmer recordings (`m.idle`, `m.idle2`) are already in the bake.

## ECLIPSE: blocks, held hands, faces and three looks

1. **Blocks.** Watch the whole countdown. Each block should leave the floor in her hand and stay there until it's on the tower. Then watch the tower fall: she crouches 25 cm from it now, not 35. Say if a block passes through her.
2. **Held hands.** Watch the walk out and the row of five in the flight. Hands should stay joined, with no fingertips through another hand.
3. **Other guided hands.** The thumb closes differently and the forearm turns with the hand. Look at Dad and Luke on the fence and at Lyla's scan.
4. **Faces.** No shot should cut off a face for more than a moment.
5. **Before and after.** Film once as built and once with `-storyOldMotion touch,heels -storyOldShots heads`. The new take finishes the tower 1.4 s later, so line the two up by scene, not by time.
6. **Three looks that are off.** Take matched stills with `-storySnap "<seconds>" -storyOut <folder>`, once as built and once with `-storyNewLooks all`. The folder's `cues.txt` lists every scene with its time: use the walk out for `moon`, the take-off for `flames` and the puddle's own scene for `puddle`. Vote on the three one by one. If one wins and the frame time holds, switch it on in `StoryEye.cs` (`SoftMoon`, `RoundPuddle`, `RealFlames`) and update HUM-16.
7. **Heels (GRAVITY).** Watch everybody turn out of the door, and Lyla walk to the puddle. A heel should lift with the toes flat, and nobody should sink into a lunge ([before and now](../../reports/2026-12-28-rolling-heels/README.md)). Say so if a heel pops up or a foot goes through the floor.
8. **Arms and footing (PENDULUM).** Watch the girls on the walk out: their free arms should hang and swing, not stick out. Compare with `-storyOldMotion arms,gaits,pivots` ([before and now](../../reports/2026-12-28-easy-arms/README.md)). Say so if a hand shakes while it rests or holds another.

## Report

Receipt in `docs/reports/2026-12-28-nova/README.md` with the commit, what you saw at each step and the clip links. Update HUM-14, HUM-15 and HUM-16 in the [master list](../MASTER_LIST.md#g1--chapter-one-the-hum). Tell Paul in one line whether the arms look calm now.
