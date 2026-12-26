# First Contact cloud targets

December 26, 2026 · [Cloud plan](../../plans/astra/9-unity-in-the-cloud.md) · [Windows quality criteria](../../plans/quality-loop.md)

| Unity target | Use | Player |
| --- | --- | --- |
| First Contact WebGL (`first-contact-webgl`) | Screenshots, clips and a separately approved family-site package | SpaceDragon browser template, WebGL 2 fallback |
| First Contact Windows x64 (`first-contact-windows-x64`) | Judge lighting and materials on a physical GPU. Measure frame intervals without recording. | SpaceDragon.exe, Direct3D 11, graphical release |

**IMPLEMENTED** in Unity Build Automation. Both manual targets follow `build/together`, project `unity/SpaceDragon`, Editor 6000.6.7f1, Windows 11 24H2 Micro, Library caching, strict mode. No webhook, repeating schedule, paid disk or automatic publication. Both use the Windows host allowance, including WebGL. Run one at a time and check the same revision before comparing. Keep the project's combined 150-minute monthly stop. Unity labels Windows-hosted WebGL builds experimental.

**VERIFIED** by reopening both saved configurations. The project showed 0 of 200 Windows minutes consumed before testing. The [pre-export hook](../../../unity/SpaceDragon/Assets/Editor/SpaceDragonCloud.cs) runs FirstContactProject.Setup to replace the default lab scene list and template. Leave the dashboard scene override empty. Windows additionally includes the chapter files under StreamingAssets/Story. The WebGL player runs the original First Contact route. Start Windows with `-storyOff` for the matching route or normally for The Hum.

## Capture the WebGL player

Use a clean extraction of the web output with index.html at `unity/SpaceDragon/Builds/Web/index.html`. From the repo root with npm dependencies and Chrome installed, run `node tools/unity/serve.mjs`. In a second shell run

```sh
SPACE_DRAGON_FORCE_WEBGL=1 SPACE_DRAGON_WEB_CLIP=1 node tools/unity/verify-browser.mjs artifacts/unity/first-contact-web
```

The verifier checks the pod, scan, desk, pause and reload, and writes five stills, a silent canvas-only pod-to-map.webm and report.json. Check the video for a black or frozen canvas before sharing. Only the tested WebGL output is a [family-site](../../../tools/family-site/README.md) candidate. This does not deploy it.

## Review the native player

Keep the extracted player and its data folder together. View the home and yard lighting on the intended Windows GPU. Run this separately with the game window focused and recording off.

```powershell
./tools/unity/benchmark-windows.ps1 -PlayerPath 'C:\Games\FirstContact\SpaceDragon.exe' -HomeReview
```

The home check requires the detailed house and a desk spawn. It warms up the interior desk view, measures a full minute at 1366 × 768 with the frame cap and v-sync off, and writes native-home-measurements.json locally. Use homeP95Ms and homeWithinBudget (below 16.7 ms), not the rolling snapshot or capture frame rate. The ten-second arrival diagnostic remains available without -HomeReview. These are fixed views, not a human playthrough.

**NOT TESTED at configuration time** — Unity cloud player exports, browser playback and physical Windows performance. The clip recorder was tested separately on a moving canvas, without a Unity player. No human **REVIEWED** status or release approval.

## Tracking updates

Use the WebGL and Windows split above for SD-152 and SD-155. Keep The Hum's Windows review separate from browser media.
