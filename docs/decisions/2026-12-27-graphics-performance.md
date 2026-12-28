# SD-167 · Graphics and performance standards

December 27, 2026 (ET) · [Owner request](../../ideas/INBOX.md#december-27-2026--graphics-and-performance-standards-sd-167) · [Standard](../engineering/GRAPHICS_AND_PERFORMANCE.md) · [Verification](../reports/2026-12-27-graphics-performance.md)

**CONFIRMED** by Paul. Use the lessons from [Isto Inc.’s Unity guide](https://www.youtube.com/watch?v=fBQvL5YR3eg) as working standards for graphics and performance. Apply them to new or changed models, materials, lighting and graphics settings in the existing Unity project. Record what looks better from the player’s camera and what it costs in motion. A matched comparison can reject an attractive change if it obscures play or introduces hitches.

**Implementation choice.** Use the existing Unity/URP and Blender paths, distinguish shader conventions and evaluate changes in reversible steps. Follow [SD-072](2026-10-31-unity-channel-alignment.md) and the shared [SD-110 Unity decision](https://github.com/paulmalmquist/space_dragon/blob/82251e7ee979148343e7cdfb35b76f9834990aa6/docs/decisions/2026-12-18-unity-authority.md). Use the shared Windows route targets for production comparisons. Keep [SD-061](../plans/PRODUCTION_VISUAL_FOUNDATION.md) browser goals and prior measurements scoped to their own players.

**PROPOSED** settings and experiments still need evidence. This adds a review procedure to [SD-166](https://github.com/paulmalmquist/space_dragon/blob/82251e7ee979148343e7cdfb35b76f9834990aa6/docs/research/2026-12-27-visual-uplift.md). It leaves existing art direction, tested defaults, gameplay, build budget and release authority intact. No pipeline switch, purchased tools, new asset rights or scene-wide rebuild follows from a tutorial.
