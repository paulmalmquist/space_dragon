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
