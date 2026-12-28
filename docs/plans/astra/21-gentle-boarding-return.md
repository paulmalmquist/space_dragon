# Prompt 21: a gentle turn home after boarding, on the Lenovo

**Tracking:** DF-16 · written December 28, 2026 · the Lenovo, **Local** · start from `build/together`

**Paste:** `Read docs/plans/astra/21-gentle-boarding-return.md on build/together and do it.`

The METEOR boarding film (`90d79ef`) kept Luke's suit in frame on both returns, and its receipt says the handoff back to the hatch is quick. The cloud measured why and fixed it outside Unity; this is the Unity half. Run it after prompt 20, in the same thread, with the Dogfight rebuild you already make. All rules from [this folder's README](README.md#rules-every-prompt-shares) hold. No cloud build: the December budget is spent.

The code word for this change is **PERIGEE**. Check the corner of the screen before you film.

## What was wrong

The position meter for boarding only measured where the camera was, never where it pointed, and it never gave the camera the visible suit to look at, as `DogfightBoarding.PresentBoarding` does. A new aim meter (`BoardingAimTests`) flies the same run that way. With METEOR's aim:

- The suit jumps the last tenths of a metre into the hatch in one frame when it is aboard, and the aim jumped with it. The turn's jolt was 1,009 deg/s² at 60 Hz and 18,755 at 240 Hz, growing with the frame rate.
- The aim held the suit until the last tenth of the handoff (`1 - (1 - weight)^20`) and then unwound at up to 135 deg/s.

## What changed

`BoardingCameraState.CalmAim`, on. Off returns METEOR's aim exactly.

- The jump into the hatch is carried as an offset that eases away over about half a second, keeping the aim's speed.
- The aim has its own two springs: on to the suit as they leave (14/s) and, once they're aboard, off the hatch slowly (5/s, about 1.6 s). The seat goes home at `HomeResponse` (5/s instead of 8).
- **Measured outside Unity:** return jolt 1,009 → 609 deg/s² at 60 Hz and 18,755 → 517 at 240 Hz, now flat with frame rate; peak turn home 135 → 119 deg/s; the suit's centre stays in frame at every rate, lowest at 70% of the way to the bottom edge, as before. 405 of 405 Dogfight state tests, Dogfight compile check clean.

## Do

1. Pull `build/together`, run the Dogfight EditMode tests (the five `BoardingAimTests` included) and rebuild the Dogfight for Windows. All must pass.
2. Rerun the boarding rehearsal exactly as in the METEOR receipt: `-phase0Probe -phase0Route boarding`, then `-boardingUncapped`, then `-phase0Film`, each with its own empty `SD_PHASE0_OUTPUT`, and `node tools/phase0/boarding.mjs <60> <fast> <film>`. Report the suit-outside-frame count (must stay 0), frame pacing and camera peak beside METEOR's.
3. Watch both returns in the film. The view should settle back behind the dragon in about a second and a half after the hatch closes, with no flick at the hatch. If the hatch view now lingers long enough to hide a threat, say at what time; don't retune yourself.
4. Push the film to `lenovo/results` under `docs/reports/clips` and make a side by side with the METEOR boarding take.

## Report

Receipt in `docs/reports/2026-12-28-perigee/README.md` with the commit, the table and the clip links. Update DF-16 in the [master list](../MASTER_LIST.md#g5--dogfight). Tell Paul in one line whether the return feels calmer.
