# SENTRY · Find off-screen contacts in Oscar

**January 1, 2027 · DF-07 · IMPLEMENTED**

Oscar’s Dogfight HUD now points toward off-screen enemies in both chase and cockpit views. A double chevron means a contact is behind the camera. Cockpit tracks keep their tag numbers. The arrows have a dark outline for contrast over the Earth.

The chase HUD had a fixed vertical clamp of 115 to height minus 290. At 320 × 180, the scaled HUD is 360 units high and the clamp ends at 70. Off-screen contacts to the side, below and directly astern could all land on that same row. The cockpit used mirrored perspective coordinates for rear contacts. The new bounds scale with the viewport, and the arrow follows camera-space direction through the eye plane. A directly astern contact lands on the lower edge and uses the same double chevron as other rear contacts.

[Managed layout sample](cue-layout.svg) shows the six markers from the HUD's line geometry on a plain background. The cockpit sill is schematic.

| Check | Result |
| --- | --- |
| Dogfight state suite | VERIFIED outside Unity. 737 passed, including 10 new cases covering left/right bearing, zero depth, directly astern, short and wide windows, and invalid inputs. The direct-astern cases caught and corrected the screen-axis sign. |
| Dogfight reference-assembly build | VERIFIED. Zero warnings and errors. |
| Separate player assembly check | VERIFIED against reference assemblies. Windows Dogfight and 16 WebGL player assemblies passed. |
| Build stamp and repository checks | VERIFIED. 29 build-stamp cases passed. Foundation structure and reference inventory passed. The repository suite ran 135 cases with one LFS-dependent skip. |
| Native Unity Editor or Windows player | NOT TESTED. The next eligible Dogfight capture should follow a target past the camera during a roll, including behind and below the cockpit glass. Check tag visibility at 320 × 180 and on a wide display. |

Tracking updates for DF-07 are queued in the [quality loop](../../plans/quality-loop.md#waiting-for-next-cloud-build). Base `7d1f726d7d0c869a7846a7036704953d27691012`. The change is scoped to the HUD and can be undone by reverting its integration merge.
