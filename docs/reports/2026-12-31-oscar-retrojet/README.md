# Oscar’s retro braking and orbital skim

**RETROJET · December 31, 2026 · SD-197 / DF-04 · IMPLEMENTED**

In the Dogfight cockpit, ask Oscar for a full stop or hover. The ship slows along its current drift and holds when it reaches zero. While slowing, the command drives the same forward retro jets, air brakes and sound as manual braking. At an orbital world, the clearance boundary pushes the ship out and removes the velocity into the surface. Steering, outward velocity and paid rolls remain live there.

## Evidence

Base `bd4e386bfec9ff2a7e7650c3e0e62f35467f7af1`. Six new cases failed with the original equations and passed with the fix. The stop cases cover 30, 60 and 144 Hz, the last fractional step and steering away after the stop. Orbital cases cover inward and outward velocity, the center fallback and roll completion.

| Managed 60 Hz comparison | TRANSMIT | RETROJET |
| --- | ---: | ---: |
| Speed on the first braking step, starting at 67.36 m/s | 72.73 m/s | 66.30 m/s |
| Final position error from the stop along the original drift | 8.75 m | Under 2 mm |
| Forward travel in the first 1.5 s of an orbital graze | 3.30 m | 17.90 m |

[Matched motion plots](motion.svg) use the same inputs and the Dogfight managed math stand-ins. The baseline uses the original cockpit braking and orbital equations. The plot shows the measured path and speed.

| Check | Result |
| --- | --- |
| `dotnet test tools/unity/dogfight-statetest` | VERIFIED, 727 passed, including the six regressions. |
| `dotnet build tools/unity/dogfight-compile` | VERIFIED, zero warnings and errors against reference assemblies. |
| `dotnet run --project tools/unity/web-player-check` and its regression probes | VERIFIED, Windows Dogfight and 16 WebGL player assemblies compiled against reference assemblies. All probes passed. |
| Build stamp, project and cloud tooling checks | VERIFIED, 29 build-stamp and 67 cloud-tool cases passed. Repository suite passed 134 cases with one LFS-dependent case skipped. Foundation and reference inventory checks passed. |
| Unity Editor, Windows player, propulsion visuals and audio | NOT TESTED. The next native capture should run the typed full stop after a boosted turn, verify that the existing brake effects start and clear at the hold, interrupt a second stop with steering, then skim the orbital boundary and steer clear. |

The game uses its existing ship, attachments and sound cues. Revert the integration merge to restore TRANSMIT’s behavior. The Windows capture is queued in the quality loop for the next eligible build.
