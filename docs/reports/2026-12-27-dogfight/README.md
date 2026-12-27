# HALO on the Lenovo

**VERIFIED** The Windows Dogfight rebuilt from `dd1bbb4b34827bdc59d39827c1b3cf377fb70ddb` with Unity 6000.6.7f1 and `tools/phase0/run-windows.ps1 -Scenes Dogfight`. All 456 Dogfight EditMode cases passed, including 19 boarding cases. The first import needed two equivalent NUnit assertions for the Editor's test framework.

**NOT TESTED** Human play. Timing and movie checks follow separately.

The companion WebGL build and its 456 tests also passed. Browser play is NOT TESTED. The player stamp is HALO. No cloud build was requested.

## Switch timing

Unity Windows at 1280 × 720. Single real-time samples, one minute per row. The seven pilots all won, passed all eight route checks and held 60 fps. No frame over 33 ms. Values include the first roll. These are elapsed frame intervals, separate from fixed-step video.

| Configuration | p95 ms | Worst ms |
| --- | ---: | ---: |
| All five | 16.980 | 18.115 |
| Smooth slow motion off | 16.899 | 19.710 |
| Camera lean off | 16.914 | 17.855 |
| Realistic sound off | 16.935 | 25.554 |
| Propulsion states off | 16.922 | 18.016 |
| Mecha panels off | 16.951 | 20.729 |
| All five off | 16.932 | 22.066 |

The p95 spread was under 0.09 ms. With all five enabled p95 was 0.048 ms higher than with all five disabled and the worst frame was 3.95 ms shorter. This close to the display interval a single sample does not separate that difference from scheduling noise. The recorded flight bed remained its own setting in all seven samples.
