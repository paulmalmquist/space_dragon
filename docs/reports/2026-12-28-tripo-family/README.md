# The family in motion · Lenovo review

December 28, 2026 · SD-176 · [Source figures and turnarounds](https://github.com/paulmalmquist/space_dragon/tree/49c1f086/docs/reports/2026-12-28-tripo-family). Local Windows Unity 6000.6.7f1, branch `quality/tripo-family` from `49c1f086`. The models came from descriptions. No family photos were used. All five remain disabled in the game.

## Import

| Figure | Humanoid avatar | Manual bone assignments | Enforce T-Pose | Unity triangles |
| --- | --- | --- | --- | ---: |
| Paul | Valid | None | Valid on import | 59,472 |
| Maria | Valid | None | Corrected, then valid | 58,852 |
| Luke | Valid | None | Valid on import | 59,614 |
| Lyla | Valid | None | Valid on import | 57,296 |
| Luna | Valid | None | Valid on import | 58,380 |

Each FBX supplied its own avatar. Unity mapped 52 human bones automatically on every rig, including all required bones. The Editor’s AvatarSetupTool reported zero pose error after enforcement. Maria started at 3.805552, the only nonzero reading. Her corrected rotations survived FBX reimport and a fresh Editor session.

URP Lit uses the supplied normal map and a copy of each base texture with smoothness in alpha, computed as 255 minus the green byte of the corresponding roughness map. The figures have no speech or blink shapes. Review only, with no change to the chapter cast or the game’s scene list.
