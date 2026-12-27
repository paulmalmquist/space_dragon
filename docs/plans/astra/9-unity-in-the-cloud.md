# 9. Unity without the laptop

**Use the existing manual targets on `build/together`.** Follow the [cloud build budget](../quality-loop.md#cloud-build-budget) before any request. No new accounts, keys, paid minutes or settings changes.

## Build budget first

- Prove changes with the [non-Unity checks](../../../tools/unity/cloud/README.md#before-a-build) or on the Lenovo. After any cloud failure reproduce and fix it on the Lenovo, then batch it for the next milestone. Never retry the build.
- Keep the [waiting list](../quality-loop.md#waiting-for-next-cloud-build) current. Request one build for a milestone the family would notice, at most one per target per UTC day. If the free minutes are unknown or insufficient, keep batching.
- Reuse a successful export for checks and recordings. After a milestone, log the code word, changes, minutes and link to its 60 fps recording. If pushes trigger builds, log the evidence and tell Paul without changing the setting.

## Which target to use

The [two manual targets](../../reports/2026-12-26-cloud-targets/README.md) use the same `build/together` revision. **First Contact WebGL** supplies gameplay screenshots, clips and the family site. **First Contact Windows x64** on a physical GPU is the reference for lighting, materials and frame time. Use `-storyOff` on Windows to compare the same First Contact route as the web player. A browser frame rate cannot pass the Windows quality check. Keep publishing separate from capture.

## The goal

The game gets built, opened and photographed with the Lenovo off. The night shift sees its new models in the real game, and Paul can open the latest version in a browser.

## Why this route

- The laptop's license is Unity Personal. As we read [Unity's terms](https://unity.com/legal/editor-terms-of-service/software), it can't be used on a build server. **Never install or activate Unity on GitHub's computers or your own cloud computer, even if it works.**
- Unity's own build service is allowed. Every account gets 200 Windows and 100 Linux minutes a month for free.
- The project already makes web builds, and it already has scripts that open one in a browser and check it.

## Read first

- [Why the cloud](../../decisions/2026-12-24-cloud-not-laptop.md), and the [asset workshop](../../../tools/asset-workshop/README.md) with its workflow. Use the same habits: pinned versions, cached downloads, one page of results.
- On `integrate/story-to-build`: `unity/SpaceDragon/README.md`, `tools/unity/run.ps1`, `run-playground.ps1` and `run-dogfight.ps1`. They show what gets checked before Unity opens, and which method sets up and builds each scene.
- `tools/unity/serve.mjs` and `verify-browser.mjs`, for opening First Contact's web build.
- On `art/night-shift`: `tools/night_shift/README.md` and `NightShiftSlots.cs`, for connecting the slots.

## Original planning questions · resolved

The [verified exports](../../reports/2026-12-27-cloud-films/README.md) answer both questions. Reuse that evidence.

1. Can Unity's service build **First Contact** for the web, and in how many minutes? That scene has the sofa, TV, desk and shelves. On the Lenovo, a warmed-up Dogfight web build took two minutes. The first one in the cloud will take much longer, so time the second one too.
2. Can a browser without a graphics card draw that build well enough to photograph? GitHub's machines already play the older browser versions that way, slowly.

## Then build it

- **One workflow** checks the prepared files, starts a build at Unity, waits, downloads it, opens it, takes the fixed pictures and reports. It's started by hand at a milestone, never by every push and never on a schedule.
- **One build shows both looks.** The game reads the slot list when it starts, so the same build can show the old sofa and the new one. That halves the minutes.
- **Connect the eight new models** in First Contact, Town Drive and Dogfight, switched off by default, with version 0 behind every one. For the [three newest](https://github.com/paulmalmquist/space_dragon/blob/art/night-shift/docs/reports/2026-12-24-night-shift-two/README.md):
  - The cars keep the material names that Unity uses for paint, wheels and brake lights. Racks and spoilers were checked against `TownDriveFleetRacks.cs`.
  - Swap the fighter in before `SpawnWave` makes the enemy three times bigger. The slot loader refuses any other scale and keeps the old one.
- **Pictures of the real game,** old beside new, on the workshop's page. The night shift's judge looks at those now, not only at Blender's.
- **A native speed check.** Run the Windows player on the Lenovo with the home review switch. The full minute of frame intervals stays on that machine.
- **A minute budget.** Every report says what the build used and what's left. Stop for the month at 150 Windows or 80 Linux minutes, and don't start a job that the remaining minutes can't finish.

Town Drive and Dogfight now share the existing Windows export with The Hum.

## Owner gates

Get Paul's approval before putting a playable version of the game at a public address or building anything else on top of a scene. Until publication is approved, keep the player as a download attached to the run. The [family website](../../../tools/family-site/README.md) remains separate.

## Prove it

- With the laptop off, one command goes from a new model to pictures of it in the game.
- Exercise intentional failures only in offline tests. The first line of the report should say why the scene failed.
- A missing or damaged model shows version 0.
- In the old and new pictures from one build, only the new thing changed.
- No key shows up in a log. Everything in this repository's runs is public.

## Two things already noticed

- On GitHub's machines, four of your five models rebuilt file for file. The sofa's shape matched exactly, but its texture was packed differently from yours. Two GitHub runs and a third computer all agreed with each other, using Blender's official 4.3.2 download. Yours may be a different build of 4.3.2. Rebuild the sofa with the official one, using `tools/asset-workshop/get-blender.sh`.
- Unity's service takes the scene list from its settings or from a method it calls before the build. The build settings in the project list only LaunchLab and OrbitLab.

## Paul's setup, once

Setup is complete. Use only the [two configured manual targets](../../reports/2026-12-26-cloud-targets/README.md) and existing service bindings. If they are unavailable, log the blocker and keep working offline.
