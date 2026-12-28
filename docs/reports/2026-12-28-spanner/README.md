# SPANNER · The moving plate and the racer

**SD-182 · December 28, 2026 · Windows development player · both switches off.** [Prompt 25](../../plans/astra/25-subsystem-targeting.md) and [DF-18 through DF-23](../../plans/MASTER_LIST.md#g5--dogfight). The gameplay treatment remains PROPOSED.

## First pass

**IMPLEMENTED** on [26003f14](https://github.com/paulmalmquist/space_dragon/commit/26003f144497abb4af6fbc725a06bf7a142179d7). [81fdebd1](https://github.com/paulmalmquist/space_dragon/commit/81fdebd10858cb46ad57899874975e8dcf9a5a1a) also sets the sabotage recorder to the same 60 pictures and 48 kHz game mix as boarding. The original pilot set the simulation to 60 Hz while the recorder expected 30. First build GUID `171da5a4e686436eb3ec6f0489c8e36c`, 371,589,799 bytes.

Unity setup passed, 515/515 EditMode cases passed, and the Windows build succeeded. Boarding without the switch completed one unassisted dismantle and one recall with 0 of 1,518 outside samples off screen. The first sabotage runs defeated the craft, but failed the 0.12 m latch check. All five had one Lyla scan, one Luna sabotage, zero windows closed and no help.

| Original run | Land / open (s) | Worst gap during Sabotage | Frames over 33 ms, active seconds |
| --- | ---: | ---: | --- |
| Hidden 60 | 7.09 / 8.54 | 0.516 m | 90.52 ms at 1.948 |
| Hidden uncapped | 7.19 / 8.63 | 0.146 m | 79.24 ms at 1.936 |
| Windowed 60 | 7.11 / 8.56 | 0.566 m | 83.52 ms at 1.948 and 40.44 ms at 6.981 |
| Windowed uncapped | 7.19 / 8.63 | 0.239 m | 81.96 ms at 2.013 |
| Fixed 60 film | 7.13 / 8.58 | 0.730 m | No live timing |

The first two measurements used a hidden window. That uncapped run reached 559.52 fps, so the comparison uses the visible player. Bringing the original 60 Hz window forward overlapped the second slow frame. Every live run had a stall on launch.

In the scene, the flyer followed the previous position of the moving latch. The test had already moved the craft first. Also, Luke's suit was ready at startup but the first deployment loaded Luna's suit. [e2e235a5](https://github.com/paulmalmquist/space_dragon/commit/e2e235a59fb5a8a928d515dd2eb25c51f6448cef) brings the scene into the tested order and loads the selected saboteur's suit during initialization only when the large craft is enabled. Neither change adjusts a threshold, trajectory, input or camera setting.
