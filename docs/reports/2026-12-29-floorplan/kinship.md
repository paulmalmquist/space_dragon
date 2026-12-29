# KINSHIP · The Hum

December 29, 2026 · SD-176 · [Four Windows recordings and viewer](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-29-KINSHIP) at `0248b287` · [Earlier HOMECOMING](homecoming.md)

## Implemented on lenovo/floorplan

* `064f92a7` gives each Tripo actor an articulated fabric collar. It unfolds under the jaw at the point where that character’s suit reaches the neck. The same control tucks shirt edges and clears loose hair, and reverses when the suit comes off. It preserves the existing armor, skeleton and wardrobe triangle order.
* The five existing description-based characters now have 30 controls each. Their painted eyes follow gaze targets. Eyelids close faster than they reopen, cheeks respond to smiles and brows move as a phrase begins. Mouth shapes ease into each other and back to rest. Breathing, small shoulder turns and speech nods are layered on the existing animation before hand and foot placement.
* The family reacts to the signal at different times. Dad rests a hand on his thigh. Luna cups the core and walks up to it without stretching both arms out. In the first recording the outer band rotated away from her fingers. At `a39e9976` she steps closer and the ring steadies for each pat. [Sampled contact frames](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/clips/2026-12-29-KINSHIP/three-pats.jpg) show three contacts separated by lifts.

## Verified

The Windows replay used a private PALMETTO copy and the current chapter assemblies. The KINSHIP player windows were 14:20:42–14:28:19 and 14:29:12–14:30:31 ET, coordinated with BULWARK. No shared Editor, project changes in the build checkout, cloud build, new Tripo job or merge. The viewer and recordings are separate from HOMECOMING.

* The full automatic run at `064f92a7` reached all five suit markers, all seven flight rings and the next chapter. The opening and yard clips come from this run. The portrait reel uses a separate camera study with the same actors and recorded lines. For the final ending, a second Windows run at `a39e9976` started with `-storyAuto 1 -storyBeat 9` and reached the ending. Its first pre-roll frame was excluded from picture and sound.
* All four H.264 videos passed FFmpeg decoding and stereo AAC length checks. Edge played all four from local disk, sought to all 23 markers and reached all four endings. The narrow viewer had no horizontal overflow.
* The packed cast and wardrobe check passed for all five. A separate geometry audit found zero reversed collar triangles over 290 sampled poses. The managed chapter suite passed 11/11 including collar reversal and speech and eyelid tests at 30 and 60 Hz. Camera checks passed 4/4. After the final gesture adjustment, the three performance tests and the two resume cases for beats 9 and 10 passed again.
* Matched uncapped Windows opening runs on Lenovo AMD Radeon used 1280 × 720, fixed 1/60 s simulation steps and no video capture. Across 3,356 measured update intervals after 160 title frames, median and p95 went from 5.49 and 7.57 ms in HOMECOMING to 5.71 and 7.84 ms in KINSHIP. One KINSHIP frame at the opening transition took 44.40 ms. Neither run lost focus. These are single runs, separate from the videos’ fixed frame rate.

## Reviewed and open

No shirt or chest skin showed through the closed collars in the sampled close-ups. On Paul, Maria and Luke, the dark fabric leads the light by one to three frames. Luke’s illuminated ring briefly glints through the ribbing. Extreme head angles and hair contact still warrant review during live play. Eyes remain part of the textured face. The five Tripo actors are temporary and family approval is open.

No fresh integrated export, Unity EditMode, live controller or web gameplay check was performed in this pass. A new Blender session was unnecessary. The existing project assets were revised by the chapter converters.
