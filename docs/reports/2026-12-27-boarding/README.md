# Boarding and party guard · Lenovo

## Luke’s Arena

**IMPLEMENTED** and **VERIFIED** in the METEOR Windows player at `9c73c3aa39613c3bc9e816c2034c7a627b00f8ce`. HALO's lunge and interpolation changes are both still on and unretuned. Use `Play Space Dragon.cmd -All`, then **10** to try Luke with Mom, or **3** with Dad. C blocks for Luke. V asks the other hero to block. Controller equivalents are left and right on the D-pad. One adult is active at a time. The character uses the Arena stand-in. Enemies target Luke. A hit still gives the same soft knockback.

**VERIFIED** The 92 Traversal EditMode cases include all 16 ArenaSmoothness tests. Two initially failed because a rounded-down delta sum left the block visible for an extra frame. The expiry comparison now tolerates at most a tenth of a microsecond. All 143 managed campaign tests passed, including new checks for that boundary. The player used an isolated save and sent a virtual D-pad press through the normal input loop.

| Simulated update rate | First visible | Visible frames | Duration |
| ---: | --- | ---: | ---: |
| 30 | Press frame | 18 | 0.6 s |
| 60 | Press frame | 36 | 0.6 s |
| 240 | Press frame | 144 | 0.6 s |

![One luminous dome over both Arena heroes on the press frame](dome-60.png)

**REVIEWED** The physical display reports 60 Hz. Full refresh and V-Sync at 60 are therefore the same setting. With V-Sync on, the approaches ran at 60.1 fps. Also tested uncapped with V-Sync off, 291.7–308.1 fps on approach. The latter figures are renderer rates, not monitor refresh. Both times, dodging the iguana gave zero hits, standing still gave one, and standing with the dome gave one party save and zero hits. The red lane, a committed forward surge and recovery read as one lunge. I saw no late reaction in the sampled frames. In the straight-on staged start the sidekick marker can overlap the attacker. The dodge makes the movement clearer. I did not measure a 4 ms visual delay by eye. Local evidence is in `artifacts/lenovo-dec27/guard1`.

**NOT TESTED** Human reactions and a physical controller. HEL-03 still awaits the owner's selection. SU-03 awaits the packing design. Neither is switched on.

Tracking updates — PB-02 passed the clock checks and the player rendered a shared dome. AR-05 ran in both pacing modes.

## Part A · METEOR boarding checks, 19:24 ET

**Hold for another recording.** Boarding stays off in the normal tuning. The [HALO to METEOR comparison](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-halo-to-meteor/side-by-side.mp4) shows the ordinary flight path, zero restarts on both sides. The separate boarding take is not ready.

**IMPLEMENTED** in the local Windows candidate `d73b0515`. B deploys on a confirmed lock, Space works and B recalls. The placeholder leaves the dragon and the camera hands back on both returns. DF-17 stays open. Holding course makes the handoff easy to follow, but leaves the pilot unable to steer away from threats outside the member's view. Human feel is NOT REVIEWED.

**VERIFIED** 460/460 Unity Dogfight EditMode cases including 23 boarding cases, and 400/400 managed Dogfight cases. On the AMD Radeon Windows player, `node tools/phase0/boarding.mjs <60> <uncapped> <film>` gave these one-minute samples from the same build.

| Mode | Mean fps | p95 ms | Worst ms | Frames above 33 ms | Camera peak m/s² |
| --- | ---: | ---: | ---: | ---: | ---: |
| Capped | 59.99 | 17.003 | 19.265 | 0 | 218.43 |
| Uncapped | 223.95 | 5.679 | 11.926 | 0 | 231.72 |

The member finished aboard after one dismantle and one recall in both samples. The capped run logged help. Work was requested but progress stayed at zero for 300 frames after docking. The uncapped run was unassisted. The 1.06× ratio is descriptive only, since the two routes used different help. The separate 1,095-picture film logged no help but recorded variable simulation steps and an empty audio file. It failed the 60 fps verifier. No silent or speed-adjusted clip was posted as a pass.

### Two more camera checks at 19:41 ET

The fixed clock and game mix worked in 868d563b. Its two unassisted minutes had no frames above 33 ms. The capped p95 and worst were 17.019 and 17.663 ms, uncapped 5.753 and 13.239 ms. The 2,184-picture recording ran for 36.4 seconds at 60 fps. Luke was hard to see during the handoff.

The [normal flight comparison for 62ba3ea4](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-meteor-868d563-to-meteor-62ba3ea/side-by-side.mp4) is separate from the boarding run. In the latter the new aim kept the capsule legible during docking. It left the bottom edge on the first return for 19 frames (1,325–1,343). The recording had 2,162 pictures and matching 48 kHz stereo sound. Both live routes completed without assistance, with peak camera acceleration of 223.15 and 230.35 m/s² (1.032×). The capped minute had one 42.903 ms frame and a 17.173 ms p95. Uncapped was 6.302 ms p95, 14.067 ms worst, zero above 33 ms. Keep DF-16 open for a clean return and repeat measurement.
