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

## Boarding on the Lenovo

[Watch the two flights with game sound](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/2026-12-27-boarding/boarding.mp4) · 36.18 s · 1280 × 720 · 60 fps · 2,171 original pictures · Unity GameVoices stereo, 48 kHz.

**IMPLEMENTED** and **VERIFIED** on Windows, Unity 6000.6.7f1, METEOR `90d79efe`, D3D11 Ultra, AMD Radeon Graphics. The opt-in rehearsal used build GUID `87fdf04966e94ae0b615f7e75275c65f`. All 460 Dogfight EditMode cases and 400 standalone cases passed, including 13 boarding state, 6 handoff and 4 pilot checks. The two minute-long runs had no image capture. The film uses a separate fixed clock.

| Run | fps | p95 ms | Worst ms | Frames >33 ms | Peak acceleration m/s² | Suit centre outside frame |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Capped | 59.98 | 17.06 | 22.86 | 0 of 3,599 | 223.02 | 0 of 1,855 |
| Uncapped | 206.94 | 6.28 | 14.33 | 0 | 228.25 | 0 of 6,736 |
| Film | 60 fixed | — | — | — | 223.67 | 0 of 1,857 |

The same player completed both launches and returns in all three runs. It acquired the first lock, deployed with B, held Space through docking, dismantled one fighter without automatic help, returned, then deployed again and recalled halfway. One finisher kill, no new death path. No pause or inactive samples. Camera weight and positions came from each game frame in `boarding.csv`. The uncapped peak was 1.023× the capped peak, under the proposed 1.25× limit. Rerun with `-phase0Probe -phase0Route boarding` and an empty absolute `SD_PHASE0_OUTPUT` folder per run. Add `-boardingUncapped` for the second run or `-phase0Film` for the third. Analyze with `node tools/phase0/boarding.mjs <60> <fast> <film>`.

**REVIEWED** in sampled frames and audio. The pale placeholder now sits on the fighter while it banks. I saw the breakup and the return under the dragon, with no obvious camera passage through a wing. The hull briefly masks the suit near the hatch. Initial takes lost the suit, produced no sound at 60 Hz or let automatic help do the work. The pilot now keeps its own keyboard, and the capture uses the same fixed game step and voice mixer as the long films. An intermediate build (`62ba3ea4`) missed 19 of 1,857 suit positions and had one 42.90 ms frame in its capped minute. Delaying the aim handoff kept the suit in frame on the repeat. The cause of that isolated long frame is unknown. Earlier runs remain local.

**DF-17 stays OPEN.** Holding course made the return predictable, but I could hear the alarm and see damage while the dragon itself was out of sight. Keeping the existing threat cues matters. No immunity or spelling pause was added. A supplied sidekick takes priority, otherwise Luke is the placeholder. Who should board remains open.

**NOT TESTED** by a person or with a physical pad. The automated route uses real keyboard input events, not a human playtest. No release approval.

### METEOR · 90d79efe · both returns in frame

**[Watch Luke board, dismantle one fighter and recall halfway on the second trip](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-meteor-boarding-90d79ef/boarding.mp4)** · [player and frame data](../clips/2026-12-28-meteor-boarding-90d79ef/boarding.json)

The separate boarding route passed without help. Both live minutes had zero frames above 33 ms. At 59.98 fps the p95 was 17.063 ms and the worst 22.862 ms. At 206.94 fps the p95 was 6.283 ms and the worst 14.333 ms. The peak camera accelerations were 223.02 and 228.25 m/s², 1.023× against the 1.25× test bound. The rendered camera matched. All 1,857 outside samples put the suit centre inside the frame. The sampled views show the placeholder following the fighter through the turn, breaking free, returning clear of the wing and coming home again on recall. The handoff back to the hatch is quick. The camera test measures the centre, so it cannot rule out every one-frame mesh intersection.

The 1,280 × 720 Windows recording has 2,171 pictures at 60 fps and 36.183 s of matching game sound. The clip shows the enabled test route. Human steering feel remains open. [Modified Free Dragon Character 3D by Oscar Creativo](https://sketchfab.com/3d-models/free-dragon-character-3d-by-oscar-creativo-443971c0f42a49e5bedc0bfe2b544407) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) · [Earth imagery](https://github.com/paulmalmquist/space_dragon/blob/90d79efe35f61251583b34acb40bcb999975b001/unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/PlanetSatellite-v001/planet-satellite-v001-NOTICE.txt) · [flight audio credits](https://github.com/paulmalmquist/space_dragon/blob/90d79efe35f61251583b34acb40bcb999975b001/unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/AudioOpen/AUDIO_CREDITS.md).

## STARDUST installed on the Lenovo

**New to play** — On a lock, press B to send Luke out, hold Space to take the fighter apart and press B again for early recall. In Luke’s Arena, C guards Luke and V calls Mom’s party dome when she is his partner.

**VERIFIED** the standalone Windows players and Story are stamped STARDUST `29429360f6929e2dc3f7e1c02925f60a810c4589`. Use `Play Space Dragon.cmd -All` and choose 4 for Dogfight, 10 for Luke with Mom, 3 for Luke with Dad. The Windows tuning export has boarding on. In run `20261228-010918-637-24440` the Arena subset passed 14/14, and Dogfight passed 460/460 on each build target. The [ordinary STARDUST flight](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-meteor-to-stardust/side-by-side.mp4) has zero restarts. The separate [two boarding trips](../clips/2026-12-28-meteor-boarding-90d79ef/boarding.mp4) and the live acceleration and shield checks above used the earlier players. The later PERIGEE aiming changes are outside this build.

**NOT TESTED** with a human pilot, a physical controller, Mom leading or an isolated shield sound check. Keeping the dragon on course still leaves it exposed while out of view. HEL-03 and SU-03 remain pending.
