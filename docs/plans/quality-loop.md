# The quality loop

**Started:** December 25, 2026 · **Branch:** `build/together` · **Run by:** the Claude session for the Space Dragon channel, twice a day · **Tracking:** SD-155

A fresh session picks the work up from this page. Read it first, then the newest entry in the log at the bottom.

**Since December 27, every cycle works from the [master list](MASTER_LIST.md).** Paul asked for "measurable progress and standards" tied to his story and vision. The master list names every play and review environment, breaks each into parts with a number to reach, and ranks the gaps. The backlog below is kept as history and for jobs that only the Lenovo can do. What's worst in each scene's newest clip is under [Scene reviews](#scene-reviews).

## Cloud build budget

**Read this before any Unity Build Automation request.** Overnight on December 26 to 27, the cloud builds used most of the month's free Windows minutes. Paul, December 27 (CONFIRMED):

> Ok don't build as often then just make adjustments in a way that we can improve with fewer builds

And, on when to build:

> After you feel you've reached a milestone

**Paul's rules · December 27, effective immediately**

1. Batch on `build/together`. Never touch `main`. Keep [Waiting for next cloud build](#waiting-for-next-cloud-build) current as work lands.
2. **Never start or retry a cloud build to diagnose an error.** Run the [non-Unity checks](../../tools/unity/cloud/README.md#before-a-build), including the C# assembly check, or test in the Lenovo Editor first. After a cloud failure, record the target, code word, revision, minutes and failure here. Reproduce and fix it on the Lenovo. Keep the fix in the queue for the next milestone. If a submission is ambiguous, inspect history and never resubmit it.
3. **One request per milestone.** The agent judges whether the batch meets the [player test](MASTER_LIST.md#r2--unity-build-automation-cloud). Describe what Paul or the kids will notice in play. A new measurement, a compile fix or changes to tools alone do not qualify.
4. **At most one build per target per UTC day.** A failed or cancelled attempt counts. One Windows x64 export covers The Hum, Town Drive and Dogfight. WebGL is a separate target. Both use the same pool of Windows minutes. First consider reusing a green player with `fetch`, `refilm`, `rehearse`, `photos` or `home-check`.
5. **Free minutes only.** Never spend paid minutes, buy minutes, add accounts or keys, or change Build Automation settings. If pushes start Unity builds automatically, record the evidence in this log and tell Paul. Leave the setting unchanged.
6. **After each successful milestone**, record the [60 fps offline movie](../../tools/clip/README.md) with game sound, code word, engine and commit on `lenovo/results` under `docs/reports/clips`. Use the existing Windows player for recording. Log the target, build number, code word, revision, included changes, minutes used, remaining budget and clip link here. Clear only the queue entries covered by that player. If recording is blocked, log why and reuse the export when possible.

**Before requesting a build**, confirm the free Windows balance across the organization from the existing usage allowance and check the project history with `operation=inspect`. The project account cannot establish the organization balance. If either figure is unknown, keep batching. Never assume the allowance renewed when the calendar changed.

| Request | Verified date (UTC) | Target | Code word | Verified free Windows minutes left | Project minutes left |
| --- | --- | --- | --- | ---: | ---: |
| Next build | — | — | — | Unknown | 12 |

The [client](../../tools/unity/cloud/uba.py) reads this row for `build`, `windows`, `export` and `film`. Fill the row only for a tested milestone, using today’s UTC date in `YYYY-MM-DD` format, `WebGL` or `Windows x64`, the uppercase code word and whole minutes rounded down. The project balance must match the live history. Allow at least 15 minutes plus a 3-minute cancellation reserve in **both** balances. Clear the request after the attempt. Read-only operations stay available.

**What the free tier allows.** Unity's [plans page](https://unity.com/products/pricing-updates) lists, for the free Personal plan, 200 Windows minutes (Micro machine), 100 Linux minutes (Micro) and 100 Mac minutes (Standard), with 2 concurrent builds. Unity's [free plan page](https://docs.unity.com/en-us/devops/pricing/free-plan) says it emails the organization owner at 50%, 75% and 90% of the allowance, and that going over the free limit locks the DevOps project to read only until the plan is upgraded. Neither page says on which day the minutes reset. The workflow counts by calendar month in UTC; the dashboard's **Manage organization → Usage allowance** is the authority.

**December 2026 project total.** WebGL #1–8 and Windows x64 #1–5 used 138 of the project’s 150 minutes. The remaining 12 minutes fall below the 18-minute minimum. The last two were [Windows #5](https://github.com/paulmalmquist/space_dragon/actions/runs/52071619172) (10 minutes, 114 → 124) and [WebGL #8](https://github.com/paulmalmquist/space_dragon/actions/runs/52073839898) (14 minutes, 124 → 138). **No further December builds.** Wait for a verified allowance and a player-visible milestone.

### Waiting for next cloud build

Newest last. Keep each entry here until the log identifies the successful build that covered it.

| Since | What | Target | Built in |
| --- | --- | --- | --- |
| December 27 | APERTURE · [DF-02](../reports/2026-12-27-oscar-aim-zoom/README.md). Aiming eases the camera in and keeps Oscar in frame during rolls. WebGL #8 has no Dogfight scene | Windows x64 (Dogfight route) | Waiting |
| December 27 | SD-165 · [HUM-13](MASTER_LIST.md#g1--chapter-one-the-hum). The family's close look at the pod before the fence, 13 new lines. Voices are in `sounds.snd` | Windows x64 and WebGL (The Hum) | Waiting |
| December 27 | METEOR · [PG-03](MASTER_LIST.md#g6--lukes-playground). Luke's Playground draws Luke on the smooth path and glides kerbs. On the Lenovo in [prompt 18](astra/18-cloud-upgrades-on-the-lenovo.md) | Windows x64 (Playground) | Waiting |
| December 27 | METEOR · [TD-07](MASTER_LIST.md#g3--town-drive). Four street props that won their blind vote, switched on. [Prompt 18](astra/18-cloud-upgrades-on-the-lenovo.md) part B | Windows x64 (Town Drive) | Waiting |
| December 28 | NOVA · [HUM-14](MASTER_LIST.md#g1--chapter-one-the-hum). Guided hands move at a person's speed; Lyla carries each block longer. On the Lenovo in [prompt 20](astra/20-calm-hands-on-the-lenovo.md) | Windows x64 and WebGL (The Hum) | Waiting |
| December 28 | PERIGEE · [DF-16](MASTER_LIST.md#g5--dogfight). The camera turns back to the dragon gently after boarding, no flick at the hatch. On the Lenovo in [prompt 21](astra/21-gentle-boarding-return.md) | Windows x64 (Dogfight route) | Waiting |
| December 27 | SUNBEAM · [SD-168](../reports/2026-12-27-town-drive-surfaces.md). Town Drive windows and mapped road, grass and trim preview with `-townSurfaces` | Windows x64 (Town Drive) | Waiting |
| December 27 | SKYLIGHT · [SD-168](../reports/2026-12-27-town-drive-surfaces.md). Align the preview panes to the imported houses and bind finished stucco | Windows x64 (Story and Town Drive) | Waiting |
| December 28 | UMBRA · [DF-04](../reports/2026-12-28-oscar-thrust/README.md). Oscar's exhaust changes direction cleanly between boost and brake. Live boost cues end at tank exhaustion | Windows x64 (Dogfight route) | Waiting |
| December 28 | ECLIPSE · [HUM-14 and HUM-15](MASTER_LIST.md#g1--chapter-one-the-hum). The Hum's camera keeps everyone's eyes in the picture. Lyla's blocks stay in her hand and held hands stay together. On the Lenovo in [prompt 20](astra/20-calm-hands-on-the-lenovo.md) | Windows x64 and WebGL (The Hum) | Waiting |
| December 28 | ECLIPSE · [DF-16](MASTER_LIST.md#g5--dogfight). The boarding suit slows down for the enemy and for the hatch, and the view follows calmly. On the Lenovo in [prompt 19](astra/19-visual-uplift-on-the-lenovo.md) part E | Windows x64 (Dogfight route) | Waiting |
| December 28 | Looks that are off. **Voted on real frames, and only missing a timed minute:** The Hum's `-storyNewLooks puddle,flames` ([HUM-16](MASTER_LIST.md#g1--chapter-one-the-hum)) and the garden center trip's `SD_TOWN_FIXES=lenses,wires` ([TD-09](MASTER_LIST.md#g3--town-drive)). **Still to film beside the default:** the tall sign up close (`SD_TOWN_FIXES=signs`) and the Dogfight's `-dogfightNewLooks earth,travel` over SALVO's Earth ([DF-12](MASTER_LIST.md#g5--dogfight)). They need no build of their own ([vote](../reports/2027-01-01-real-frames/README.md)) | Windows x64 (The Hum, Dogfight, Town Drive) | Waiting |
| December 28 | [M10](MASTER_LIST.md#how-things-are-measured). Close-up photos of the four street props that are on, with [`street-photos`](../../tools/unity/cloud/README.md#compare-the-street-props), and new pictures of the sofa, sedan, van and fighter, whose bump maps were misread until now ([why](../reports/2026-12-28-screenshot-judge/README.md#bump-maps-were-read-as-colors)). The screenshot judge scores both. They need no build of their own | Windows x64 (Town Drive, Dogfight) and WebGL (First Contact) | Waiting |
| December 28 | GRAVITY · [HUM-04](MASTER_LIST.md#g1--chapter-one-the-hum). In The Hum, heels lift when people turn and walk on, so their bodies dip much less. On the Lenovo in [prompt 20](astra/20-calm-hands-on-the-lenovo.md) | Windows x64 and WebGL (The Hum) | Waiting |
| December 28 | DAYSTAR · [SD-171](../reports/2026-12-28-town-drive-defaults.md). Town Drive defaults, vehicle shadows and lane contrast. Lenovo Windows verified on Town `7f781ed9` and Story `1340023a`. | Town Drive and Story | Waiting for cloud |
| December 29 | WAYPOINT · [DF-23](../reports/2026-12-29-racer-deck/README.md). Keep the racer deck in view longer and show its latch cue while the boarding tether pulls. | Windows x64 (Dogfight racer route) | Waiting |
| December 29 | BEARING · [DF-16](../reports/2026-12-29-hatch-view/README.md). Keep the suited flyer and open hatch together in frame. Point to the hatch on the way back. | Windows x64 (Dogfight boarding route) | Waiting |
| December 30 | TRANSMIT · [SD-197](../reports/2026-12-30-oscar-helm/README.md). Tap R3 to change views, hold to speak and use R3 + B to cancel. A manual roll takes back the helm. | Windows x64 (Dogfight cockpit) | Waiting |
| December 31 | RETROJET · [SD-197, DF-04](../reports/2026-12-31-oscar-retrojet/README.md). Full stop follows Oscar's drift with retro jets and brake audio. Orbital grazes keep sideways motion. | Windows x64 (Dogfight cockpit) | Waiting |
| January 1 | PENDULUM · [HUM-04 and HUM-14](MASTER_LIST.md#g1--chapter-one-the-hum). In The Hum, the girls walk with their arms down, hands lie still and feet rest on edges. On the Lenovo in [prompt 20](astra/20-calm-hands-on-the-lenovo.md) | Windows x64 and WebGL (The Hum) | Waiting |
| January 1 | MOONRISE · [PG-07](MASTER_LIST.md#g6--lukes-playground). Luke's Playground starts with the brighter night. The old one: `-playgroundOldLooks night` | Windows x64 (Playground) | Waiting |
| January 1 | SENTRY · [DF-07](../reports/2027-01-01-oscar-contact-cues/README.md). Follow edge arrows to off-screen enemies in both Oscar views. Double arrows mark contacts behind the camera. | Windows x64 (Dogfight route) | Waiting |
| January 2 | FLIGHTLINE · [Cockpit missile ripples](../reports/2027-01-02-oscar-cockpit-ripple/README.md). The next tag is visible and a shot waits for a clear lock in the current frame. | Windows x64 (Dogfight cockpit) | Waiting |

Already built, so not waiting: NEBULA steering and the ECHO sound mix (Windows #4, filmed) and QUASAR's walk meter (an outside-Unity tool). QUASAR's street props are now listed above, since four won their vote.

## What Paul asked for (CONFIRMED, December 25, 2026)

> I want you to just orchestrate the agents to make the game higher quality before we get to my experience

> The instruction I gave to start was photo realistic, gta V level (not 6) is reasonable

> You don't need me to be able to achieve that

> Just keep upgrading the 3D assets and work around whatever problems you might have

> The other thing is making the motion smooth and lifelike. We have railway up for certain operations here which you should be aware of.

> I'm watching the dogfight demo and the barrel roll isn't very smooth, sounds are all pretty lo fi 8 bit. Needs to be smoothed without my involvement

And his "Yeah" to this chase camera for the Dogfight, proposed in the channel the same evening: behind the ship and a little above it, with the ship in the lower third; the camera trails a little on turns and catches up; it banks only part of the way with the ship, so the horizon stays mostly steady in a barrel roll; the field of view widens and the camera falls back on boost; a light shake only on hits and near misses. A cockpit view on a toggle comes later.

> Need the dragon to bit a bit more mecha and show the variation in boosting and breaking through propulsion animation

What that changes:

- **Quality comes before Paul plays.** The rule "don't polish what nobody has played" in the [Astra prompts](astra/README.md) no longer blocks quality work on existing scenes. It still blocks new story or levels on top of a scene.
- **The look bar is photoreal, at the level of GTA V** (2013 consoles, 2015 PC), not GTA VI. "Photoreal" here means believable light, materials and scale, not film quality.
- **The pick is delegated.** Look changes still arrive switched off, then the Lenovo's fixed views, the frame-time gate and the night shift's blind judges decide whether they switch on. Paul isn't asked.
- **3D assets and smooth, lifelike motion are the two main lines of work.** Work around blockers. Stop only for something truly his: money, his accounts, `main`, releases and publishing.

Everything else in [AGENTS.md](../../AGENTS.md), the [shared prompt rules](astra/README.md#rules-every-prompt-shares) and the [protected list](../decisions/2026-12-24-assets-without-review.md#what-it-doesnt-change) still holds: no family likeness, the dragon and the house layout are not touched, nothing about the kids leaves the laptop, and no purchases or new accounts.

## The bar, as things a machine can check

GTA V's look comes from a handful of things working together: soft contact shadows where objects meet, real sky light, wet or worn materials that catch reflections, believable scale, and dense small detail on the street. Each line below is a target for the Unity scenes on the Day 1 to Day 2 route (First Contact with the house and Space Blocks, then Town Drive), with what the game does today.

| Area | Today (read from the generated settings, December 25) | Target |
| --- | --- | --- |
| Rendering path | Forward, in First Contact and Town Drive | Forward+, so lamps, screens and car lights can all cast light |
| Contact shadows | No ambient occlusion in any renderer | URP screen-space ambient occlusion, about half resolution |
| Color | Grading mode set to low dynamic range | High dynamic range grading, ACES, white balance for the time of day |
| Shadows, house | 35 m, 2 cascades, 1024 map | 2048 map, soft shadows on high; the room is small, so distance can stay short |
| Shadows, street | 120 m, 4 cascades, 2048 map | Keep; add contact detail with ambient occlusion and decals |
| Indirect light | Old light probes; no probe volumes | Adaptive probe volumes baked for the house and the street |
| Reflections | Probe blending off | Blending and box projection on for rooms; one probe per room |
| Surfaces | Much of the house is solid color; the SUV and drone have no texture maps | Every surface the camera gets near has color, normal and roughness maps from a scanned or procedural source |
| Texture detail | Not measured | About 5 pixels a centimetre up close indoors, about 2.5 on the street |
| Sky | Generated | A free scanned sky for day and night, used for light and reflections too |
| Film effects | None | Subtle vignette and lens flare. Motion blur, depth of field, grain and chromatic aberration stay optional (VR rule R8) |
| Frame time on the Lenovo | 60 a second in small windows | 95% of frames under 16.7 ms at 1366 × 768 in the house, under 33 ms on the street, or a lower tier switches on |

### Motion

Motion counts as much as the picture. A still frame can look real and still feel like a toy when it moves.

| Area | Target |
| --- | --- |
| Frame pacing | No frame over 33 ms in a one-minute sample on the route, and the slowest 1% under 25 ms |
| Physics | Fixed-step physics with interpolation on everything the camera follows, so a car or the hero never stutters between steps |
| Camera | Follows on a damped spring in late update, never snaps except on a cut, and settles without wobble |
| Walking and running | Blended starts, stops and turns, with no feet sliding over the floor and feet that meet steps and slopes |
| Transitions | Every animation change blends over about 0.15 to 0.25 seconds unless it's meant to be sudden, like a hit |
| Cars | Body roll, pitch on braking and wheels that turn at the speed the car moves |

GTA V pictures stay out of this repository, because it's public and they're not ours. A judge compares against the written targets above, and anyone who wants to hold a screenshot beside the game does that on the laptop.

## Who does what

| Work | Where | Why there |
| --- | --- | --- |
| New and better models, materials and skies | Cloud. Push to an `art/<name>` branch; the [asset workshop](../../tools/asset-workshop/README.md) rebuilds and photographs them on GitHub | GitHub's machines can download Blender and Poly Haven. This channel's own machine can't |
| Judging a model | Two fresh agent sessions, through [the night shift's blind ballots](../../tools/night_shift/README.md#blind-readers) | The maker never judges |
| Scoring a build's pictures, and switching off a model that looks worse than the old one | Cloud, by itself after a cloud run: the [screenshot judge](../../tools/screenshot_judge/README.md) | It needs no Unity |
| Render settings, connecting the models, building, frame times | The Lenovo, [prompt 11](astra/11-photoreal-on-the-lenovo.md), after [prompt 1](astra/1-get-it-playable.md) | Only the Lenovo has Unity. Unity's free license isn't allowed on GitHub's machines |
| A smoothness meter: jumps in speed, camera and turning, read from the recorded movement runs | Cloud | The movement rules already run outside Unity, step for step, with recorded runs |
| One program with a title screen | Cloud, [prompt 10](astra/10-the-front-door.md), on `build/front-door` | Already under way |

## One cycle

1. **Read** this page, the [master list](MASTER_LIST.md), `git log` on `build/together`, the newest receipts under `docs/reports`, and GitHub's latest runs. Don't trust the log without checking.
2. **Pick one job from the top of the [gap table](MASTER_LIST.md#the-gap-table),** highest gap first, skipping rows that wait on Paul or the Lenovo when this cycle can't move them. A receipt that shows something broken on the route still comes first. Broken beats prettier. Check that no other session's branch already holds the job.
3. **Measure before.** Run the tool named in the part's row and write down the value. If no tool can measure it, building the tool is the job.
4. **Do it on its own branch.** Models on `art/<name>`, everything else on `quality/<name>`. Pull first. Never rewrite another agent's branch.
5. **Measure after, and prove it** with every check that runs without Unity, and for models, the workshop's rebuild, photographs and blind vote. Write the before and after values, the status and the new gap score in the part's row on the master list, re-sort the gap table, and add a line to its change log.
6. **Merge into `build/together`** only when every check passes there. Look changes go in switched off. If only a player can show the change, add it to [Waiting for next cloud build](#waiting-for-next-cloud-build). Start a cloud build only under the [cloud build budget](#cloud-build-budget), at a milestone.
7. **Give the build a new code word** when the cycle changed anything a player can see, hear or feel, as [Code words](#code-words) says. Docs-only cycles keep the current one.
8. **Write a line in the log below,** with the code word, the before and after values, and the source and license of anything new.
9. **Tell the channel** in two or three lines: the code word, what improved, what the checks say, and whether there's anything new to play and how. "Nothing new to play" is a fine answer.

## Code words

Paul asked on December 26: "Ok in the test lab when I watch it.. can you put a code word and list of enhancements I can expect". So every Unity player shows a small stamp in its lower-left corner, the code word and the short commit, for example `COMET · 62d6ad4 · F2 what's new`. F2 opens **What's new**, the list for that code word. The list also shows by itself for about 12 seconds the first time a new code word starts on a computer, and never in a run started with command-line options, so captures and checks stay clean. `-noBuildStamp` hides it all.

- **The one file to edit:** [`SpaceDragonBuildNotes.txt`](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/BuildStamp/Resources/SpaceDragonBuildNotes.txt). The code and the commit need nothing else. The Editor writes the commit at build time into a file Git ignores.
- **When the game changes,** pick a new code word: one word, 3 to 12 capital letters, easy to say out loud, space-themed if you like, never a family name. Move the old word to the front of `earlier`. Set `since` to the last code word, or to the last Lenovo rebuild if that's older. Replace the list with everything a player would notice since then, in plain words, one line each, up to 12, the scene first ("Dogfight: ..."). Leave out what only tests or docs see.
- **Check it:** `dotnet test tools/unity/buildstamp/tests`. It fails on a reused word, an empty or overlong list, or a line too long for the panel.
- **Scheduled runs that can't push:** put the notes change in the same patch as the game change, so whichever session pushes ships both. If two patches each picked a word, the one pushed last keeps its word and folds the other list into its own.
- **When the screenshot judge switches a model off,** its commit to `build/together` changes the next build but keeps the code word. The next patch that picks one puts the change in its list.
- **Clips:** the Editor writes `build-code-word.json` (code word and commit) beside each player it builds, which is where `tools/clip/clip.mjs` looks for a clip's label.
- **Telling Paul:** name the code word when a build is ready on the Lenovo, so he can check the corner of the screen before he plays.

| Code word | Commit on `build/together` | Since | Lenovo rebuild |
| --- | --- | --- | --- |
| COMET | first stamped build, December 26 | The mecha Dogfight rebuild, December 25 | Waiting |
| NEBULA | Town Drive spring steering, December 27 | AURORA | Waiting |
| ZENITH | Practice retired from the title, December 27 | ORBIT | Waiting |
| VECTOR | [Roll direction and scene labels](../reports/2026-12-26-vector/README.md) | ZENITH | Waiting |
| QUASAR | Walk meter, street props (off) and screenshot judge, December 27 | VECTOR | Waiting |
| SUNRISE | The Hum through bedtime and the Day 2 sunrise | QUASAR | Waiting |
| DAYBREAK | [Safe resume and installation retry](../reports/2026-12-27-daybreak/README.md) | SUNRISE | Waiting |
| SOLSTICE | [Smoother last steps](../reports/2026-12-27-solstice/README.md) | DAYBREAK | Waiting |
| ECHO | Game audio on the 60 fps picture clock for Town Drive and Dogfight | SOLSTICE | Waiting |
| BEACON | [Readable build notes and clear title pictures](../reports/2026-12-27-beacon/README.md) | ECHO | Waiting |
| HALO | Luke's Arena: eased robot lunges and a smooth drawn path at any frame rate, December 27 | ECHO | Waiting |
| METEOR | Luke's Playground: smooth drawn path and kerb glide (PG-03), December 27 | ECHO | Waiting ([prompt 18](astra/18-cloud-upgrades-on-the-lenovo.md)) |
| NOVA | The Hum: calm hands (HUM-14), December 28 | METEOR | Waiting ([prompt 20](astra/20-calm-hands-on-the-lenovo.md)) |
| PERIGEE | Dogfight: gentle turn home after boarding (DF-16), December 28 | STARDUST | Waiting ([prompt 21](astra/21-gentle-boarding-return.md)) |
| SUNBEAM | Town Drive surface preview (SD-168), December 28 UTC | STARDUST | [Lenovo](../reports/2026-12-27-town-drive-surfaces.md) · built 9f42c5d0, 189 tests and both journeys passed. Keep opt-in |
| SKYLIGHT | Town Drive pane and stucco correction (SD-168), December 28 UTC | SUNBEAM | [Lenovo](../reports/2026-12-27-town-drive-surfaces.md) · 39d53006, 190 tests and both journeys passed. Opt-in. SUNBEAM archived |
| TETHER | Luke's natural arm swing (PG-06) and chapter one's suit on the boarding member (DF-16), December 28 UTC | SKYLIGHT | Waiting ([prompt 22](astra/22-arm-swing-and-boarding-suit.md)) |
| UMBRA | [Oscar's boost and brake handoff](../reports/2026-12-28-oscar-thrust/README.md), December 28 | TETHER | Waiting |
| ECLIPSE | [Faces stay in the picture and hands hold what they touch in The Hum, and a calmer way back to the hatch](../reports/2026-12-28-clip-review/README.md) (HUM-14, HUM-15, DF-16), December 28 | TETHER | Waiting |
| GRAVITY | [Heels lift when people turn and walk on in The Hum](../reports/2026-12-28-rolling-heels/README.md) (HUM-04), December 28 | TETHER | Waiting |
| DAYSTAR | [Town Drive road visibility and surface defaults](../reports/2026-12-28-town-drive-defaults.md) (SD-171), December 28 | TETHER | Waiting |
| SPANNER | [Subsystem targeting and sabotage on a large craft, and the tether pull on racers](../gameplay/SUBSYSTEM_TARGETING.md) (SD-182, DF-18 to DF-23), off unless `-largeCraft`, December 28 | RIPPLE | Waiting ([prompt 25](astra/25-subsystem-targeting.md)) |
| WAYPOINT | [Racer tether camera and latch cue](../reports/2026-12-29-racer-deck/README.md) (DF-23), December 29 | QUICKSILVER | Waiting |
| BEARING | [Hatch framing and return cue](../reports/2026-12-29-hatch-view/README.md) (DF-16), December 29 | WAYPOINT | Waiting |
| TRANSMIT | [Oscar controller and manual helm](../reports/2026-12-30-oscar-helm/README.md) (SD-197), December 30 | VELVET | Waiting |
| ECHO | [Oscar private conversation and voice feedback](../reports/2026-12-30-oscar-echo/README.md) (SD-197), December 30. Developer panel is local only. | TRANSMIT | Waiting |
| PENDULUM | [Arms that hang and hands that lie still in The Hum](../reports/2026-12-28-easy-arms/README.md) (HUM-04, HUM-14), January 1 | TRANSMIT | Waiting |
| MOONRISE | [The brighter night in Luke's Playground, on after its vote](../reports/2027-01-01-real-frames/README.md) (PG-07), January 1 | TRANSMIT | Waiting |
| SENTRY | [Directional contact cues in Oscar’s Dogfight views](../reports/2027-01-01-oscar-contact-cues/README.md), January 1 | TRANSMIT | Waiting |

## The before-and-after clip

Paul said yes on December 26 to a 30-second side by side for each build. **Every cycle that changes the Dogfight expects one.**

- **The cloud** keeps the flight and the tools working: `FlightPath.cs` and its tests, the clip pilot in `DogfightClipPilot.cs`, and [tools/clip](../../tools/clip/README.md). Don't change the built-in flight casually: a new path can't be compared with the clips before it. If a change must alter it, say so in the log.
- **The Lenovo** makes the clip after every Dogfight rebuild, with [prompt 13](astra/13-build-clip-on-the-lenovo.md), and pushes a line about it to `lenovo/results`.
- **Telling the channel:** a cycle that changed the Dogfight says the clip is waiting on the next Lenovo rebuild. Once a Lenovo line names a side by side, the channel tells Paul what to look for in it, with the code words and the link.
- **Where it goes:** on the public `lenovo/results` branch, under `docs/reports/clips`, with a list Paul opens on his phone at https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips. Asked whether clips could go on the public repo, Paul said on December 26: "Don't care about privacy here".

## Scene reviews

Paul, December 27 (CONFIRMED, for every new clip):

> Each time a new clip lands on lenovo/results under docs/reports/clips, pull frames from it, judge signs, lighting, materials and motion against real references and docs/plans/MASTER_LIST.md, and write the worst five fixes into docs/plans/quality-loop.md under the scene's name. Fix the ones that need no Unity, run the checks and merge to build/together. Never touch main.

Worst first, from the newest films on `lenovo/results` up to [`0248b287`](https://github.com/paulmalmquist/space_dragon/commit/0248b287a52c98243b26912222ec85068b2df166) (December 29). A newer clip of the same scene replaces its list, and the log keeps what became of the old one.

- **On:** fixed and switched on.
- **Off:** written and switched off. Each row says what it still needs.
- **Asset:** needs a better model or picture, so it belongs to the [search for real-looking assets](../research/2026-12-31-real-looking-assets.md) that Paul put first on December 31.
- **Held:** can be fixed in code. Not started, because of that same pause.

Votes, measurements and links to every film are in the [January 1 review](../reports/2027-01-01-real-frames/README.md). The sources for what's real are in the [December 28 review](../reports/2026-12-28-clip-review/README.md#references).

### The Hum

[KINSHIP](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-29-KINSHIP), four films, with the flight from [LAGOON](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28T19-47-23-028Z-LAGOON-Unity-Windows-3df10fe707d5-the-hum-60fps) and the rooms from [HOMECOMING](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-29-HOMECOMING).

| | What's wrong, and when | What's real | The fix |
| --- | --- | --- | --- |
| 1 | The hologram's wing covers Maria's and Dad's faces, suit-up film 1:08 to 1:15. Its card covers Lyla | Nothing floats in front of the person a shot is about | **Held.** Turn the hologram or move the camera (`Unfold` in `StoryNight.Pod.cs`) |
| 2 | The dining chairs and orange cushions have holes you can see through, and night sky shows along the ceiling, room tour 0:17 to 0:24 | Furniture is solid, and ceilings meet walls | The story thread's. [Likely cause, and a fix to try](../reports/2027-01-01-real-frames/README.md#for-others) |
| 3 | The puddle is a flat pink cutout with zigzag edges, suit-up film 0:53 to 1:10. Boot flames have square ends, LAGOON 2:00 to 2:03 | Thick liquid has a rounded edge that catches the light. Flames narrow and fade out | **Off.** `-storyNewLooks puddle,flames`. Both won every moment on real frames. Only their frame time is missing ([HUM-16](MASTER_LIST.md#g1--chapter-one-the-hum)) |
| 4 | Skin and hair look painted, and the suits' light strips break into dots, suit-up film 0:10 to 1:18 | Skin has pores, hair has strands, and a light strip is one clean line | [VELVET](../reports/2026-12-29-velvet/README.md)'s new skin and hair are **on** and came after this film. The strips are an **asset** problem |
| 5 | Palm shadows print sharp stripes on the deck and the wall, suit-up film 0:53 | The moon is half a degree wide, so a leaf 12 m up has an edge about 11 cm soft | **Off.** `-storyNewLooks moon` didn't win. It clears people's faces but flattens the ground. A better one is held |

Next in line: button prompts sit on people's heads (suit-up film 0:05 and 0:17), the house's outside walls are blotchy, and from the air the town is plain houses with flat white windows ([VIS-05](MASTER_LIST.md#g14--the-look-across-scenes)).

Fixed, and now seen in a player: Lyla's blocks stay in her hand, held hands hold, and the camera keeps people's faces in the picture.

### Dogfight

[KLAXON](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-29-KLAXON-71492b1), with the fight at 0:12 to 0:33, and [SALVO](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-29-SALVO-b5f805f), 50 s.

| | What's wrong, and when | What's real | The fix |
| --- | --- | --- | --- |
| 1 | The dragon all but disappears against black space, KLAXON 0:18 to 0:32 and SALVO 0:30 to 0:50. Only orange lines and blue flames are left | The sun still draws a bright edge, and the Earth lights whatever faces it | **Off.** `-dogfightNewLooks earth` lights it from below. It was tuned for the old Earth, so film it over SALVO's before a vote ([DF-12](MASTER_LIST.md#g5--dogfight)) |
| 2 | Enemies are specks inside boxes, KLAXON 0:13 to 0:31 | Each kind has its own shape from far away | Clearer outlines at 200 m ([DF-30](MASTER_LIST.md#g5--dogfight)) |
| 3 | The HUD's text is small and dim, and "Development Build" covers a corner | Numbers you can read at a glance | The Lenovo's, in the HUD file |
| 4 | The ground stands still. The same coast is below at SALVO 0:16 and 0:18. Up close, clouds and desert are smears | It passes at the ship's own speed and stays sharp | **Off.** `-dogfightNewLooks travel` moves it. Sharper pictures are DF-30's |
| 5 | Engine flames are hard cones with a dark blue outline, and the laser beams bend near the muzzle, SALVO 0:12 | Flames are brightest at the nozzle and fade out. Beams are straight | **Held** |

Smaller: a white ball glows beside the tail, KLAXON 0:18 to 0:31. I couldn't find what draws it.

Better since the last list: the Earth is bright, with coasts, blue sea and air, and streaks of color have replaced the purple clouds.

### Boarding

[Luke and the racer](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28-quicksilver-98c6fbf) from QUICKSILVER, 24 s, and [the suit's flight](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28-close-flight-4d57dff) from PALMETTO, 20 s.

| | What's wrong, and when | What's real | The fix |
| --- | --- | --- | --- |
| 1 | On the way home Luke hangs in one pose in one spot while the panel says 24 m/s, 0:15 to 0:20 | The ground passes, and arms and legs keep correcting | **Off.** `-dogfightNewLooks travel` moves the ground. His pose is held |
| 2 | Nobody sees him climb in. At 0:20 the ship's panel is back while he still floats ahead of the dragon | He reaches the hatch and goes in | **On** since this film: [BEARING](../reports/2026-12-29-hatch-view/README.md) keeps him and the open hatch in view. Not seen in a player yet ([DF-16](MASTER_LIST.md#g5--dogfight)) |
| 3 | The helmet is a plain shiny ball, red for Luke and pink in the suit's flight, where a gap shows at the neck, 0:04 | A visor, a rim and a sealed collar | **Asset.** The five helmets wait for Paul ([HEL-01 to HEL-03](MASTER_LIST.md#g13--helmets)) |
| 4 | Up close the racer is smooth gray lumps with flat ovals, 0:11 to 0:13. The large enemy is a bumpy dark egg with plain orange tubes, suit's flight 0:05 and 0:08 | Panel lines, vents and worn edges | **Asset** ([DF-08, DF-30](MASTER_LIST.md#g5--dogfight)) |
| 5 | He flies upright like a stiff doll at 120 to 166 m/s, 0:05 to 0:09 | The body lies into the flight, arms back | **Held** |

Fixed, and now seen in a player: the suit stops at the hatch, and it's big enough to follow.

### Town Drive: the garden center

[RIPPLE](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28T18-59-57-696Z-RIPPLE-Unity-Windows-7ada7ec950d4-town-drive-60fps), 2:57, on the original map.

| | What's wrong, and when | What's real | The fix |
| --- | --- | --- | --- |
| 1 | Red lights look unlit, with a pinhead of red in a black box, 0:48 | A signal lens is 8 or 12 inches wide (20 or 30 cm) | **Off.** `SD_TOWN_FIXES=lenses` won every moment on real frames. Only its frame time is missing ([TD-09](MASTER_LIST.md#g3--town-drive)) |
| 2 | Parked cars are plain boxes with flat squares for lights, 1:12, 2:10 and 2:30 | Curved bodies, and glass you can see through | **Asset** ([TD-08, TD-28](MASTER_LIST.md#g3--town-drive)) |
| 3 | The store's pillars, walls and inside are nearly black beside the bright lot, 1:20, 1:58 and 2:04 | Shade still shows detail | [Prompt 19](astra/19-visual-uplift-on-the-lenovo.md) parts A and C ([VIS-01, VIS-03](MASTER_LIST.md#g14--the-look-across-scenes)) |
| 4 | The big limbs of the shade trees shine like metal, 0:33, 0:48, 2:40 and 2:52 | Bark is rough and dull | The Lenovo's. [What it isn't, and what's left to check](../reports/2027-01-01-real-frames/README.md#for-others) |
| 5 | The tall sign's back is a blank black board, 2:04 to 2:30 | Signs are painted on both sides | **Off.** `SD_TOWN_FIXES=signs`. It needs a stop beside the sign before a vote |

Smaller: the overhead wires are bright white, 0:42 to 0:48. Thin dark ones (`wires`) are off, won every moment and only need their frame time. The dash says P at 33 mph. Plants have big flat folded leaves, 1:32.

### Town Drive: the afternoon

[RIPPLE](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28T19-10-58-637Z-RIPPLE-Unity-Windows-7ada7ec950d4-town-afternoon-60fps), 2:45, on the mapped streets.

| | What's wrong, and when | What's real | The fix |
| --- | --- | --- | --- |
| 1 | People are white balls with caps and button eyes, 0:47, 1:18 and 1:52 | Clothed adults and children | **Asset.** Generic figures only, never a likeness |
| 2 | Long rows of the same tan box, 0:40, 1:02 and 2:30 | Tile roofs, porches, shutters and palms | **Off.** Florida houses are built ([TD-25, TD-26](MASTER_LIST.md#g3--town-drive)). Better ones are part of the asset search |
| 3 | Flat, empty green ground with almost no trees, and roads with straight edges and no curbs, 0:40 to 2:30 | Curbs, worn verges, leaves, cracks and shade | **Asset** ([VIS-02](MASTER_LIST.md#g14--the-look-across-scenes)) |
| 4 | The helper floats above the ground, 0:47 and 1:17, and the shopping bags float ahead with no hands on them | Feet press on the ground, and hands hold the bags | **Held.** By my calculation each stride keeps both feet about 6 cm up (`Figure.Pose` in `TownDriveAfternoonView.cs`) |
| 5 | The dash says P the whole way | D while driving | **Off.** `SD_TOWN_FIXES=1`, not voted on ([TD-09](MASTER_LIST.md#g3--town-drive)) |

Smaller: bushes are smooth green domes, and the last driveway stops short of the road, 2:42.

### Luke's Playground

[DAYSTAR](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28-playground-3bbf18f7bd82), 60 s, and [both nights side by side](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28-daystar-night-3bbf18f).

| | What's wrong, and when | What's real | The fix |
| --- | --- | --- | --- |
| 1 | Too dark, above all by the lake and on the dock, 0:14 to 0:45. One wall is burned out, 0:05 | Films light a night so you can still see people and the ground | **On** since January 1: the brighter night won every moment. The nearly black part falls from 37% to 22%. The water by the dock and the tree trunks are still black ([PG-07](MASTER_LIST.md#g6--lukes-playground)) |
| 2 | The dock is one big tabletop, and its light changes along a ruled line, 0:37 | Boards with gaps, grain and worn edges | **Asset.** I don't know yet what draws the line |
| 3 | Houses, walls and the fence are plain slabs with glowing windows | Trim, roof tile and rooms behind the glass | **Asset** ([VIS-05](MASTER_LIST.md#g14--the-look-across-scenes)) |
| 4 | The moon's reflection is a round white blob at the shore, 0:18 | A long, broken streak toward you | The Lenovo's. The water needs small waves |
| 5 | Practice sparks are flat diamonds that burn out to white up close, 0:21 | A small bright core with a soft glow | **Held** |

Smaller: a wall fills half the picture, 0:12. A hard line splits the colors on Luke's back, 0:30.

### Launch and Orbit

[Launch](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28-daystar-launch-3bbf18f), 25 s with two takes, and [Orbit](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28-daystar-orbit-3bbf18f), 64 s, both from DAYSTAR. This is their first list ([LO-06](MASTER_LIST.md#g4--launch-and-orbit)).

| | What's wrong, and when | What's real | The fix |
| --- | --- | --- | --- |
| 1 | The planet has corners and is one flat blue, launch 0:05 to 0:13 and all of orbit | A smooth curve with land, sea, cloud and a thin blue line of air | **Held.** It's Unity's plain ball, painted blue (`LaunchLabProject.cs`). The Dogfight's Earth could take its place |
| 2 | The pad and the dragon are nearly black, 0:00 to 0:03 and 0:13 to 0:16. About half the ground can't be seen | A launch pad at night is floodlit | **Held.** Light the pad |
| 3 | The recorded climb doesn't match the live scene around it. It shows a flat green floor under a navy sky, 0:16 to 0:23, and then the picture jumps to black space | One sky, blue at the ground and black at the top | **Held.** Record the climb again after rows 1 and 2 |
| 4 | The pad is a bare gray square with three black posts, and its edge hangs among the stars, 0:04 to 0:05 | A pad stands in a place, with a horizon | **Asset** |
| 5 | Clouds are big smears, 0:06 to 0:08 and 0:18 to 0:21 | Clouds have edges and depth | **Asset** |

Motion: neither film repeats a frame.

## Backlog, Day 1 to Day 2 route first

Kept from December 25. The [gap table](MASTER_LIST.md#the-gap-table) now decides the order; each job below is a part on the master list.

| # | Job | Where | State |
| --- | --- | --- | --- |
| 0 | **Dogfight feel and sound** (Paul, December 25): smooth barrel roll, the chase camera he said yes to, and realistic sound in place of the 8-bit beeps | Cloud for code and tests, Lenovo to rebuild and listen | Code merged December 25; waiting for a Lenovo rebuild |
| 0a | **Dogfight dragon more mecha, and boost and brake you can see** (Paul, December 26) | Cloud for code and tests, Lenovo to rebuild and look | Code merged December 26; waiting for a Lenovo rebuild |
| 0b | Dogfight sound from recordings (Paul, December 26, SD-157): real jet, wind and air-brake recordings in place of the synthesized flight bed and whoosh. The Lenovo found nothing better in Sonniss on December 25, so these come from CC0 and CC BY sources through the [sound workshop](../../tools/sound-workshop/README.md) | Cloud for code and files, Lenovo to rebuild and listen, [prompt 14](astra/14-hear-the-recorded-flight.md) | Code and files merged December 26; waiting for a Lenovo rebuild |
| 1 | Render settings above, as a "photoreal" look tier in the scene generators, switched off | Lenovo, prompt 11 | Written December 25 |
| 2 | Connect the eight finished models through the slot list, and switch on the ones that win in the real game | Lenovo, prompt 11 | Written December 25 |
| 3 | Fix what Monday's autopilot saw: the P that stays lit while driving, the road edge at the garden center turn, the small dark dragon in orbit, the color jump where the launch video cuts in | Lenovo, prompt 11 | Written December 25 |
| 4 | A smoothness meter over the recorded hero, arena and drive runs, as a check that fails on new jumps | Cloud, `quality/smooth-meter` | Dogfight done December 26. Town Drive steering and look-around, the family's walking, the Arena and the Playground done December 27. The Hum's camera and whole boarding trips done December 28. The house camera is next |
| 4b | Motion on the Lenovo: interpolation, the camera spring, blends, foot sliding, frame pacing | Lenovo, prompt 11 | Written December 25 |
| 4c | The street's poles, mailboxes and bins | Cloud, `art/street-props` | Done December 27: four on, the white fence off ([votes](../reports/2026-12-27-street-props/README.md)) |
| 5 | A lighter shade tree | Cloud, `art/shade-tree` | Waiting |
| 6 | New surfaces for the rescue pod, same shape and moving parts | Cloud, `art/pod-surfaces` | Waiting |
| 7 | Free scanned skies for day and night in the house and street | Cloud for the files, Lenovo to connect | Waiting |
| 8 | The rest of the living room, so one real sofa doesn't sit among flat boxes | Cloud | Waiting |
| 9 | Space Blocks' set dressing | Cloud | Waiting |

Protected and never on this list: the family and anything that looks like them, the dragon, the shape of the house and street, anything kids read or learn from, the family minivan, and anything Paul has already chosen.

## Sources and licenses of new things

Every new file gets a line here and a `license.json` beside it. No license, no entry.

| Date | Thing | Source | License |
| --- | --- | --- | --- |
| December 28 | How arms swing, hands rest and children step in The Hum | Made in code: `StoryRig.cs`, `StoryRig.Feet.cs` and `StoryStage.Hands.cs`, no outside files | Original to this project |
| December 28 | How heels lift in The Hum when somebody turns and walks on | Made in code: `StoryRig.Feet.cs`, no outside files | Original to this project |
| December 28 | The Playground's brighter night and its wooded far shore | Made in code: `PlaygroundNight.cs`, no outside files | Original to this project |
| December 28 | The Hum's camera rule, palm shade, puddle and boot flames | Made in code: `StoryEye.cs`, `StoryShade.cs`, `StoryGoo.cs` and `StoryFx.cs`, no outside files | Original to this project |
| December 28 | Traffic light lenses, bent sign letters and the tall sign's back on the garden center trip | Made in code: `TownDriveExperience.StreetDetails.cs`, `TownDriveStorefront.cs` and `DriveLettering.cs`, no outside files | Original to this project |
| December 28 | How Lyla holds her blocks, how the family holds hands, and how the boarding suit brakes | Made in code: `StoryNight.Blocks.cs`, `StoryStage.Hands.cs`, `BoardingState.cs`, `BoardingCameraState.cs` and `BoardingSuitPlace.cs`, no outside files | Original to this project |
| December 28 | The Dogfight's light from the Earth, its air and passing ground, and thinner sparks | Made in code: `EarthSky.cs`, `EarthLight.cs`, `NearOrbitBackdrop.cs` and `KillSequenceVisual.cs`, no outside files | Original to this project |
| December 27 | Town Drive mailbox, bin, street light, white fence and garden center fence | Made in Blender from code: `assets/source/night-shift/v1/street.py`, no outside files | Original to this project |
| December 27 | The family's walking in chapter one: held feet, eased turns, even steps, soft changes, steady shoulders | Made in code: `StoryMoves.cs` and `StoryRig.Feet.cs`, no outside files | Original to this project |
| December 26 | Dogfight armor panel seams, vents, shock rings, heat haze, retro jets and air brakes | Made in code: `SpacecraftWing.shader` and `WingPropulsion.cs`, no outside files | Original to this project |
| December 25 | Dogfight flight bed, roll whoosh, cockpit chimes and weapon thump | Made in code by `DogfightSynth.cs` (filtered noise and sine partials), no outside files | Original to this project |

## Railway

Paul's Railway project **Space Dragon** has one service, `space-dragon`, in production. It is [the family's website](../../tools/family-site/README.md) and nothing else, read on December 25:

- It builds from the `family-site` branch, pinned to one commit (`b6def52` on December 25), with a health check at `/models/`.
- Half a processor, a quarter gigabyte of memory, and it sleeps when nobody visits. No variables, no volumes, one address.
- It shares a monthly spending limit with Paul's other Railway projects.

How the loop uses it: the workshop's pictures already reach the models page by themselves. When a new model wins its vote, its pictures show there, so Paul can look if he wants. Pointing Railway at a newer commit of `family-site` follows the steps in the site's README, and only for pages and toys that have passed their checks. A playable game goes there only once Paul says yes to that.

What it isn't for: building models or the game. Railway's sandboxes and cloud agents could run Blender, but they'd be new paid resources on his shared limit, so the loop doesn't start any without his yes. GitHub's machines do that work for free.

## What only Paul can do

Nothing is waiting on him for quality work, except starting the Lenovo runs:

- **Paste prompt 1, then prompt 11, into Codex on the Lenovo with Local selected,** and leave it plugged in and awake. No other agent can open Unity.
- The existing [manual cloud targets](astra/9-unity-in-the-cloud.md#pauls-setup-once) need no further setup. Keep work on the waiting list while the budget is closed.

## Log

Newest at the bottom. One entry per cycle.

**December 25, cycle 1.** Read the repo and set this loop up. Found that no scene uses ambient occlusion, every scene grades in low dynamic range, the house has soft 1024 shadows and old light probes, and none of the eight finished models is in the game, because the slot list is connected to nothing. Wrote [prompt 11](astra/11-photoreal-on-the-lenovo.md) for the Lenovo to fix all three, and the motion targets. Read the Railway project: it's the family's website only. This machine can't reach Blender's or Poly Haven's download sites, so models are made through the asset workshop on GitHub from now on. No game change, so nothing new to play.

**December 25, Dogfight.** Paul watched the Dogfight that Astra built on the Lenovo today and found the barrel roll rough and the sound 8-bit. Causes found in the code: a perfect roll dropped the game to 40% speed in one frame and jumped back 0.35 s later; the camera never leaned with the ship; and outside boost there was no engine or air sound at all, so the beeps made in code were most of what you heard. Changed, each behind its own switch in `DogfightTuning` and on by default: the slowdown eases in and out; the camera follows part of the bank, sways a little through a roll and trails a little more on turns; a flight bed plays the whole time, a whoosh follows every roll, soft chimes replace the beeps, and enemy arrivals use recordings. Checked outside Unity: 289 Dogfight rule tests (8 new) and the compile check pass. NOT TESTED: how any of it looks or sounds, until the Lenovo rebuilds the Dogfight.

**December 26, Dogfight dragon.** Paul asked for a more mecha dragon and for boost and braking to show in the engines. Before, boost and brake only changed the plume's length by a little. Now, each behind its own switch in `DogfightTuning` and on by default: boost lights with a short ignition swell, the plumes lengthen, widen and whiten, three shock rings breathe along each plume and a warm heat haze builds; braking dims the plumes, fires four forward retro jets and opens four air-brake plates on the wing engines; cruise burns harder as speed rises, on the same speed value as the flight sound. The body's plates, not the eyes, teeth, tongue or horns, take an alloy finish over the dragon's own color, with armor panel seams, a slight shade change between plates and a few vents that glow hotter with engine heat. The wing engines' triangle count goes from 1,120 to 2,368. Checked outside Unity: 293 Dogfight rule tests (4 new), the compile check, and the new shader code compiled on its own. NOT TESTED: the shader inside Unity, and how any of it looks, until the Lenovo rebuilds the Dogfight.

**December 25, the first night.** Not one of the loop's cycles: a note from the story thread. Paul asked for the game itself ([SD-156](../decisions/2026-12-25-just-make-the-game.md)), so chapter one now plays straight through in Unity with its own people, house, yard, suits, town and light ([how it's built](../engineering/THE_HUM.md)). On the Day 1 route it takes the place of the old First Contact scene, so render settings and models for that scene don't show in it. Its files are in `unity/SpaceDragon/StoryData`, and its code is in `Runtime/Story`. The story thread looks after both, so leave a note here before changing them. The Dogfight, Town Drive, street props and skies are still the loop's.

**December 26, Oscar braking jets.** The four forward plumes now start in the engine casings and point away from the intakes. [The regression checks](../reports/2026-12-26-oscar-brake-jets/README.md) cover each jet and the clearance at the nose. All 297 Dogfight rules passed. The Unity visual check is open. The fix uses the existing propulsion switch and original project geometry.

**December 26, whole game.** This [pass](../reports/2026-12-26-whole-game/README.md) includes controls, scanner assistance and checkpoint recovery in `Runtime/Story`. StoryData, dialogue and chapter order stay as written.

**December 26, smoothness meter.** New check, `SmoothnessMeterTests`: it flies one scripted Dogfight run at 30, 60, 144 and 240 frames a second and on uneven frames, and fails when a jolt grows with the frame rate (a snap) or the camera's trail changes with the frame length (shake). It found two. The dragon's tilt snapped on a quick steer reversal, because the bank filter changed its tilt speed in one frame: at 240 frames a second the old filter jolts more than 2.5 times harder than at 60. Fixed with a critically damped spring (`FlightState.SmoothBank`, rate 1.7 times `BankResponse`, no overshoot). The chase camera shook when frame lengths wobbled, because its blend trails a moving seat by a distance that depends on the frame length. Fixed with the exact lag formula for a seat that moved in a straight line over the frame (`ChaseCameraState.Follow`): two half frames now land where one whole frame does, and the trail spread on alternating 1/40 and 1/160 s frames is under half the old one. Both behind switches in `DogfightTuning`, `EnableSmoothBank` and `EnableExactCameraFollow`, on by default. One older test pins the old filter's exact numbers, so it now runs with the switch off, and a new one checks the spring. Checked outside Unity: 328 Dogfight rule tests (9 new) and the Dogfight, pretend-player and journey compile checks pass. NOT TESTED: the feel in the real game, until the Lenovo rebuilds the Dogfight. Saving: this run's push was refused because the scheduled run still isn't allowed to write to the repo, so the change waits as a patch for a session that can push. Nothing new to play from this run.

**December 26, before-and-after clip.** Paul said yes to a side by side for each build. The Dogfight now has a fixed 30-second flight (`FlightPath.Choreography`, 900 frames at 30 a second: both banks, both rolls, a boosted climb, braking, a hard turn, an S-curve, breath, a missile and the wingman). The development player flies it with `-phase0Route clip`, and the existing film mode fixes the step at 1/30 s, so two builds get the same keys at the same game times. `tools/clip/clip.mjs` films it, keeps one clip per commit, and puts the previous build and this one side by side at 1920 × 540, each half labeled with the code word and commit that the build stamp writes beside each player, with the new build's sound. The Lenovo step is [prompt 13](astra/13-build-clip-on-the-lenovo.md), and each side by side goes on the public `lenovo/results` branch under `docs/reports/clips` (Paul: "Don't care about privacy here"). Checked outside Unity: 341 Dogfight rule tests (10 new), the Dogfight compile check, the clip pilot compiled against stand-in input shapes, and 13 clip tool tests, including a real side by side from two test videos. NOT TESTED: the clip pilot in a real player. The first Lenovo pair only roughly lines up, because older players can't fly the clip path.

**December 26, code words.** Paul asked for a code word and a list of what to expect when he watches a build. Every player now shows the code word and commit in its corner, and F2 opens What's new ([how it works](#code-words)). First code word **COMET**, covering everything since the mecha Dogfight rebuild: the smoother bank and steadier camera, the seated braking jets, the repair throttle fix, chapter one, save retries, the Town Drive, Arena and launch fixes, and the stamp itself. Checked outside Unity: 22 build stamp tests and its compile check. NOT TESTED: the stamp and panel in Unity and on screen, until the Lenovo rebuilds.
**December 26, recorded flight sound (SD-157).** Paul said yes to replacing the Dogfight's code-made flight sound with real recordings. The Lenovo had already listened through the Sonniss bundle and found nothing better, and Sonniss files can't go in this public repository anyway, so a new [sound workshop](../../tools/sound-workshop/README.md) lists and downloads CC0 and CC BY recordings on GitHub's machines. Five cues, all mono 48 kHz, 2.5 MB together: the engine is a real Saab J35D Draken jet running while it taxis, and the roll is the same jet flying past (both Work With Sounds / Torsten Nilsson, Wikimedia Commons, CC BY 4.0); fast air is "Strong Wind Blowing" by Flixberry Entertainment (OpenGameArt, CC BY 4.0); slow air is "Storm Arwen 2022" by Tsorthan Grove (OpenGameArt, CC0, credited anyway); the air brake is "Compressed Gas Leak SFX" by 0new4y (OpenGameArt, CC0). Credits in `Dogfight/Imported/AudioOpen/AUDIO_CREDITS.md` and on the pause panel. Three loops play at once and `FlightSoundMix` crossfades them by speed on an equal-power curve; the engine reads the same speed value as the exhaust flames. Behind `EnableRecordedFlightSound`, on by default, with `DogfightSynth` as the fallback. Checked outside Unity: 346 Dogfight rule tests after merging the clip work (5 new), the Dogfight compile check, the repository tests (4 new), and the cues rebuild byte for byte. NOT TESTED: how it sounds in the game, until the Lenovo runs [prompt 14](astra/14-hear-the-recorded-flight.md). [Receipt](../reports/2026-12-26-recorded-flight-sound/README.md). Nothing new to play until that rebuild.

**December 27, night, METEOR.** Paul asked to keep upgrading tonight. Took PG-03 from the gap table (rank 16, the first row the cloud could move alone): Luke's Playground had no meter. Built one (`PlaygroundSmoothnessTests`: sprint, jump, two swings, landing at 30, 60, 144, 240 Hz and uneven frames). Before: 9,792 m/s² at 240 Hz, 1.67× the 144 Hz value; the worst came from a kerb the rules climb in one fixed step, a 34 cm pop. After the Arena's drawn path plus a new kerb glide: 1,055 m/s², 1.07×, nothing sharper than the jump's own take-off. Rules and saves unchanged (parity 0 failures, 86 Traversal tests). Lenovo half in [prompt 18](astra/18-cloud-upgrades-on-the-lenovo.md). Nothing new of Paul's to play until the Lenovo builds it.

**December 27, night, METEOR street props.** Took TD-07 (rank 9): five street props were built but nobody had voted. Got Blender's `bpy` module running in the cloud sandbox, so the exam renders here now, then held the vote with two fresh reader sessions that saw only pictures: both 10 of 10 on the exam, the decoy turned down. Before: 0 of 5 on. After: mailbox, bin, street light and garden-centre fence won in both orders and are on; the white fence kept its original (fit tied). [Receipt](../reports/2026-12-27-street-props/README.md). Lenovo half in [prompt 18](astra/18-cloud-upgrades-on-the-lenovo.md) part B.

**December 27, night, helmets.** Took HEL-02 (rank 17): Maria's back view lit at 44.1 against the 45 floor. Rendering now works in the cloud sandbox (`bpy` 5.3.1 behind a small `blender` stand-in), so tries took a minute each instead of a workshop run. A fill light made it worse (43.1); the cause was the floor, which rendered mid-grey under the overhead light, close to her lavender shell. Darker floor (.11 → .08) and sky (.8 → .6): the [helmet workshop](https://github.com/paulmalmquist/space_dragon/actions/runs/52192038248) passes 20 of 20, Maria's back 46.3, shadow contact up everywhere. Line-up re-centred. Paul picks which switch on.

**December 27, night, round two.** Looked at the next rows the cloud could move. HUM-04: traced the two over-limit slides (240 fps 2.59 cm, uneven 2.06 cm) to one moment, Maria rolling off a stance foot in WalkOut at about 64.7 s while the recording still counts it as down; left as the row's next action, because changing the shared foot rig risks every other step and 60 fps already meets 2 cm. LO-03/LO-04 and the look and motion trials: their code exists only on the Lenovo, on no GitHub branch. [Prompt 18](astra/18-cloud-upgrades-on-the-lenovo.md) part 0 now pushes it first and switches the launch fixes on. No game change in this round, so no new code word.

**December 28 UTC, PERIGEE · DF-16 · A gentle turn home after boarding.** Clip reviewed: the METEOR boarding take on `lenovo/results` (`2026-12-28-meteor-boarding-90d79ef`, 2,171 pictures at 60 fps), newer than the ORBIT and ECHO frames NOVA reviewed. This sandbox can't fetch Git LFS files, so the review is from its `boarding.json` and the Lenovo receipt, not the picture. Ranked from them: (1) the handoff back to the hatch is quick; (2) the hull briefly hides the suit near the hatch; (3) DF-17, threats unseen while the dragon is out of view (Paul's call); (4) one unexplained 42.9 ms frame in an earlier build. Took (1). The boarding meter only measured the camera's position and never gave the camera the suit to aim at, as `DogfightBoarding.PresentBoarding` does, so it couldn't see the aim. New `BoardingAimTests` flies the same run with the suit as the focus. Before: the suit's one-frame jump into the hatch jumped the aim, a jolt of 1,009 deg/s² at 60 Hz and 18,755 at 240 Hz, and the `^20` unwind turned at up to 135 deg/s. Fix, `BoardingCameraState.CalmAim` (on; off is METEOR's aim): the jump becomes an offset that eases away keeping the aim's speed, the aim has its own springs (14/s out, 5/s home, about 1.6 s), and the seat goes home at 5/s. After: jolt 609 at 60 Hz and 517 at 240 Hz, flat; peak 119 deg/s; the suit's centre stays in frame at 30, 60, 144, 240 Hz and uneven frames, lowest 70% of the way to the bottom edge, unchanged. Checks: 405 of 405 Dogfight state tests (5 new, including one that the old aim must fail), Dogfight and journey compile checks, 29 build stamp tests. NOT TESTED in Unity or by a person. Code word **PERIGEE** (since STARDUST). Unity half: [prompt 21](astra/21-gentle-boarding-return.md). No cloud build, no new assets or licences. Next: item (2), and the hatch view's length against DF-17 once the Lenovo films it. Nothing new to play until the Lenovo rebuilds the Dogfight.

**December 28 · RIPPLE and LAGOON.** [Local Windows checks and films](../reports/2026-12-28-lenovo-pacing/README.md). Reused the existing nursery preload and reduced the wet strip’s blue reflection. The full garden drive fell from one interval above 33 ms to zero. Prepared long Story sounds during loading and moved verified file writes off the frame loop. The whole chapter fell from 15 intervals above 33 ms to five, then zero on repeat. No new third-party inputs. The separate SD-176 review used the five existing Tripo FBXs from written descriptions and Story motion data. No cast changes.

## Tracking updates

SD-155 is in the ledger and the inbox now, pointing here for Paul's words. Still to do when it's safe:

- Astra prompt rules on `main`: the "don't polish what nobody has played" line now has an exception for quality work, as above.

**December 27, First Contact in Unity WebGL.** PULSAR labels the web player and keeps the chapter on Windows. AURORA restores the visible rescue pod and adds original and candidate furniture views. The existing night shift exports and license cards are unchanged. The dashboard builds and the browser route passed. The [receipt](../reports/2026-12-27-first-contact-webgl/README.md) links the footage, comparison and outstanding native checks. No model was made the new default.

**December 27, Town Drive steering (code word NEBULA).** Motion cycle on the Day 1 to Day 2 route. Read the Town Drive's motion code first: the body's lean and dive, the chase camera's rise and turn aim and the car's in-between poses are already exact for any frame length, so they stay as they are. The one snap was the shown steering: the steering wheel and the front tyres followed the keys through a one-pole filter, so their turning speed jumped in a single frame whenever a key went down or the steering reversed. Measured with a new meter, `TownDriveSmoothnessTests`, which steers one scripted run (straight, hard right, a quick flick to hard left, straight) at 30, 60, 144 and 240 frames a second and on uneven frames. Before, the wheel's peak jolt was 671, 1,498, 3,842 and 6,528 (units of full lock per second squared), growing with the frame rate. After, with a critically damped spring (`DrivePresentation.SmoothSteering` with a carried speed, rate 1.7 times the old 14 per second, no overshoot), it is 512, 762, 960 and 1,026, settling under the spring's ceiling of 1,133, and the run ends in the same place at every rate and on alternating 1/40 and 1/160 s frames. Behind `DrivePresentation.SpringSteering`, on by default; off returns the old filter. Physics, checkpoints and the road are untouched: the shown steering never feeds back into the simulation. Checked outside Unity: the new Town Drive state tests (6, `npm run unity:drive:statetest`, new harness in `tools/unity/town-drive-statetest`), 128 town journey tests, the Town Drive parity harness (14 of 14), the journey compile check, which builds the Town Drive's Unity scripts, 346 Dogfight rule tests and 22 build stamp tests. NOT TESTED: the feel in the real game, until the Lenovo or the cloud build rebuilds the Town Drive; there is no Town Drive cloud target yet, so no clip either. Next: the look-around orbit (Q and E) still starts at full speed in one frame, then the hero and arena runs. Nothing new to play from this run.

**December 27, ORBIT.** The Windows recorder takes one picture per 1/60 second of gameplay and keeps the game's sound. Use the [offline clip checks](../../tools/clip/README.md) for the full First Contact chapter through the map. Town Drive and Dogfight have separate scripted routes for their future cloud players. Use the WebGL run for stills and state checks. Measure live speed separately.

**December 27, the master list.** Paul asked for a master list of play and review environments with measurable standards tied to his story and vision, and for candidates for deprecation. [The master list](MASTER_LIST.md) has 10 gameplay and 14 review environments, 89 parts with a number each, a ranked gap table and 14 candidates for deprecation, none acted on. Steps 2, 3 and 5 of a cycle now pick from the gap table and record values before and after. The three biggest gaps: chapter one doesn't lead into Day 2 (the title and the web build still open the older route), the last Lenovo build is 99 commits old, and nothing measures foot sliding. Docs only, so the code word stays NEBULA. Nothing new to play.

**December 27, retiring what doesn't serve the story (code word ZENITH).** Paul retired 12 of the master list's 14 deprecation candidates. The title's Practice button is gone, `Play Space Dragon.cmd` opens Space Dragon Story directly (`-All` for the old menu), and the retired documents say so at the top ([decision](../decisions/2026-12-27-retire-side-environments.md)). Checked outside Unity: 108 campaign tests (one new check), the journey compile, the WebGL player check and the build stamp tests. NOT TESTED: the title in a real build. Nothing new to play until the next rebuild.

**VECTOR · December 27 UTC** · [DF-03 and TT-03 checks](../reports/2026-12-26-vector/README.md) on [ca0061d](https://github.com/paulmalmquist/space_dragon/commit/ca0061dc484b8ee756b459d86b00319515c20780). Seven failures on the previous roll code fell to zero in 358 managed cases. Five browser routes now label their engine at both tested sizes. The Unity Dogfight comparison count remains zero until the player is rebuilt. No new art or audio.

**QUASAR · December 27, 2026 (night).** Took over three jobs from a session that stopped at its usage limit; its walk meter and street props were already pushed to `claude/gracious-carson-yulsi0` and `art/street-props`, so this run checked and merged them rather than redoing them. (1) **Walk meter** ([M2](MASTER_LIST.md#how-things-are-measured), `tools/unity/walk-meter/run.sh`): plays all of chapter one outside Unity at 30, 60 and 240 frames a second and on uneven frames. Before, feet slid 35.8 m in all, 73 cm in one go, hands jumped up to 89 cm in a frame, turns started at up to 520° a second and shoulders drifted 19.2 cm. After, at 60 fps: 3.0 m in all, worst step 7.7 cm, shoulders within 2.7 cm, turns peak 110° a second; at 240 fps nothing jumps more than 2 cm. Each part has a switch in `StoryMoves`, and `-storyOldMotion all` plays the old motion unchanged. The pick-up reach is covered by the same whole-chapter run. Still above the 2 cm standard, so HUM-04 stays BELOW. (2) **Street props**: mailbox, bin, street light, white fence and the garden centre's steel fence, three levels of detail each, from our own procedural source (`assets/source/night-shift/v1/street.py`, no third-party model, $0), photographed before and after in [the report](../reports/2026-12-27-street-props/views/). All at version 0 until each wins its blind vote. (3) **Screenshot judge** ([M10](../../tools/screenshot_judge/README.md)): first run on COMET, PULSAR and AURORA in [this report](../reports/2026-12-27-screenshot-judge/README.md). Living-room swaps: sofa WINS, TV WINS, desk TIE, shelves MIXED; none is on, so nothing switched off. One conflict fixed in merging: both branches fixed the same Dogfight-test timing flake, and `build/together`'s fix was kept. Checked outside Unity: every foundation and Unity C# step of the GitHub workflow (27 of 27, including the walk meter's 22 tests, 8 street prop tests and 8 judge tests) and 22 build stamp tests. NOT TESTED: any of it in Unity, the browser game suites (left to GitHub), and the props in a real scene. Nothing new to play until the next Lenovo or cloud build; then QUASAR shows in the corner.

**SUNRISE · December 27 UTC · HUM-11 and TT-02.** The previous title and cloud web route both skipped The Hum. The shared title now saves the pod, scan, map and chapter beat in the selected slot, keeps flying after the map reveal, and hands off once after bedtime. Day 2 uses the existing Space Blocks map. The Passenger is still unwritten in the player. The Windows title now packs StoryData and WebGL imports its textures at up to 1024 pixels. [C# checks](https://github.com/paulmalmquist/space_dragon/actions/runs/52052694732/job/160947239428) passed, including 108 contact tests (101 before), 108 campaign, 129 town journey, six steering, 358 Dogfight and 22 stamp tests. Local checks passed for foundation, 70 Python tests, 18 reference hashes, 33 cloud tests, six staging tests, asset verification, 524 Node cases with four platform skips and the production build. No new assets or licenses. The [budget inspection](https://github.com/paulmalmquist/space_dragon/actions/runs/52052170418) found 77 of 150 minutes used. RV1-03 and HUM-02 still need the physical Lenovo. A film cannot measure live frame time.

**SUNRISE · December 27 UTC · Phase 9 step 5.** The manual Windows export now selects three recording routes instead of one. The shared player includes the title, Town Drive with NEBULA steering and Dogfight with the five [open flight recordings](../../unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/AudioOpen/AUDIO_CREDITS.md). No new service configuration, asset or license. Checks outside Unity verified 158 town inputs, the five flight cues, Oscar, mechanical panels and the separate effect bank. Cloud tests grew from 33 to 40, including wrong-scene and damaged-input rejections. [Runbook](../../tools/unity/cloud/README.md). Build and playback remain separate gates.

**SUNRISE · December 27 UTC · Offline film.** ORBIT ended at the map. The new scripted run checks a fresh title, the whole night and the saved sunrise. The edit keeps synchronized 1/60-second pictures and 800 stereo sample pairs around 29 markers. Town Drive must show the steering spring moving. Dogfight must play the jet, slow and fast air, brake and roll, reach victory and restart. The separate 30-second comparison path is unchanged. The [24 clip checks](../../tests/offline-clip.test.mjs) and 43 cloud tests passed locally, including a picture and sound cut test. No new art, sound files or licenses. The older clip stays in the index. A real take needs each stamped player route.

**SUNRISE · December 27 UTC · LY-01 to LY-03.** Beyond the single playable pod scan, CH03 and CH06 now have rules for 12 area clues, five machine targets and the separate inside scan. The rules reuse The Hum’s help timing. Nine new tests cover those rules outside Unity. No new player-facing content, assets or licenses. Pictures, sounds, later chapters and play checks remain open.

**SUNRISE · December 27 UTC · FC-05 and TD-15.** The [density check](../reports/2026-12-27-scene-density/README.md) and four tests turn two unknowns into measured medians. The Hum room has 0.587 base-color pixels per centimetre against 5. The 44 road chunks have 4.923 on sampled strips against 2.5. Player close-ups and buildings need their own checks. No asset or license change.

**SUNRISE · December 27 UTC · Gate rehearsal.** Both the hands-off run and the full 60-step recording pilot [finished the chapter](https://github.com/paulmalmquist/space_dragon/actions/runs/52053820767/job/160950860276) with one reward. The 27 in-chapter events predict about 162 seconds in the final edit. The Day 2 gate now requires live controls, and an early exit releases manual physics. The mirror uses game time during recording. A silent listener stops the take after ten seconds. No new assets or licenses.

**SUNRISE · December 27 UTC · TD-04.** The old chase orbit jumped to 4 rad/s on frame one. Q and E now share the steering spring’s settling rate while preserving the 4 rad/s speed cap. Formula replay at 240 Hz reduced peak acceleration from 1,920 to 180.56 rad/s². Added four managed tests. No change to cabin steering or the road pilot. No new assets or licenses.

**SUNRISE · December 27 UTC · Hardware gaps.** TD-01 remains open. A 60-step replay places the driveway-to-street handoff at 22.38 seconds near the Lenovo’s 22.33-second spike. The December 25 receipt has no load trace. Check the navigator and first street frame separately from the 88 ms store transition on a live drive. The physical Lenovo and a matched vote are also missing for the look tiers, winning models and armor panels. No look switch changed.

**SUNRISE · December 27 UTC · Recheck.** [Ten drive tests](https://github.com/paulmalmquist/space_dragon/actions/runs/52054590500/job/160953296586) passed. Peak orbit acceleration at 240 Hz fell from 1,920 to 180.56 rad/s² with a 190.4 ceiling. The later WebGL assembly check caught a Windows-only reference in the mirror clock. Isolated the clock to Windows before submitting any Unity work. [All 117 contact tests](https://github.com/paulmalmquist/space_dragon/actions/runs/52054358175/job/160952552522) pass. The clip index now links the existing chapter, dragon, Earth, flight sound and map credits. No new media or licenses.

**December 27 UTC · HUM-02.** Zero timed chapter routes became one instrumented Windows rehearsal with eleven beats. Six new checks cover the clock data and the three-launch procedure. The gap stays at 9 pending the physical Windows measurement. No new assets or licenses. [Method and limits](../reports/2026-12-27-hum-timing/README.md).

**DAYBREAK · December 27 UTC · HUM-11, TT-02 and RV3-02.** [Save and media checks](../reports/2026-12-27-daybreak/README.md) cover invalid files, the waiting sunrise, a mid-fall exit and the eight browser views. First Contact, Town and chapter tests rose from 249 to 266. The browser waits for a verified write before each of three reloads. The handoff gap stays at 3 until a player passes. No new art or audio.

**SUNRISE · December 27 UTC · AR-05.** An [Arena test](../../unity/SpaceDragon/Assets/SpaceDragon/Traversal/Tests/EditMode/ArenaSmoothnessTests.cs) replays a standing hit and a clean sidestep at 30, 60, 144 and 240 Hz plus uneven frames. The [managed run](https://github.com/paulmalmquist/space_dragon/actions/runs/52055158415/job/160955144559) shows 2× peak acceleration for the dodge and 8× for the lunge at 240 versus 60 Hz. The regression checks protect the current upper bounds. The separate 1.25× target is still missed. No gameplay, art or license change.

**DAYBREAK · December 27 UTC · Integration.** The [full SUNRISE checks](https://github.com/paulmalmquist/space_dragon/actions/runs/52054862032) passed before DAYBREAK brought the title, chapter, camera and three recording targets into the shared branch. An earlier browser run hit a 20-second help-message timeout. The same test passed on the later revision. The generated environment board missed the chapter timing file at 9636292. Counting that file and the Arena meter brings the total to 3,336. No new assets or licenses.

**SOLSTICE · December 27 UTC · HUM-04.** At 60 fps the worst slide fell from 7.75 to 1.94 cm and total slide from 2.98 to 0.97 m. A step on uneven frames still slips 2.06 cm. The uneven run has four stutters, up from three. The gap stays at 6 against the 2 cm target. [Measurements and comparison switch](../reports/2026-12-27-solstice/README.md). No new assets or licenses.

**DAYBREAK · December 27 UTC · Windows #3 green.** [The 9636292 export](https://github.com/paulmalmquist/space_dragon/actions/runs/52057192393) took 12 minutes on the existing free allowance, 89 of 150 project minutes used before the web run. The stamp and archive covered all three routes. [Town Drive](https://github.com/paulmalmquist/space_dragon/actions/runs/52059106748) marked the hall. [Dogfight](https://github.com/paulmalmquist/space_dragon/actions/runs/52059110265) marked flight and the three recorded loops. Both stopped in OfflineFilm.ReadListener with InvalidOperationException at frame zero. No silent movie was published. The chapter records separately.

**ECHO · December 27 UTC · Sound recovery.** The two affected recording pilots now feed the same clips and live sound events to an offline stereo mix on the picture clock. The film report requires Unity GameVoices. Pan and low-pass filtering approximate the native mix. Ordinary play uses the original Unity output. The [five flight recordings](../../unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/AudioOpen/AUDIO_CREDITS.md) and existing effect bank keep their licenses. No new media, drivers or audio settings.

**December 27 UTC · Windows #3.** DAYBREAK passed the [Windows rehearsal](https://github.com/paulmalmquist/space_dragon/actions/runs/52059117056) with two cold restarts, one sunrise and a playable map. HUM-11 drops from 3 to 0. TT-01 and TT-02 pass in the player. HUM-02 remains at 9 for hardware timing. ECHO checks 800 stereo samples per picture before encoding. The ten original flight and combat WAVs passed the decoder and sample count check. No new assets or licenses.

**DAYBREAK · December 27 UTC · Browser verification.** [WebGL #7](https://github.com/paulmalmquist/space_dragon/actions/runs/52057315100) at 9636292 passed all eleven beats, pause, a reload during flight and two Day 2 restarts. The sunrise appeared once, with one piece and one note. [Eight images](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-27T05-14-15-067Z-DAYBREAK-Unity-WebGL-963629259ce4-first-contact) passed the local frame and hash checks before publication at ccac039. The 15-minute build brought the project to 104 of 150 minutes. Browser software rendering is a route check. The synchronized movie uses the Windows export of that same commit. No new source assets or licenses.

**DAYBREAK · December 27 UTC · RV3-04.** [The Hum](../reports/2026-12-27-cloud-films/README.md) now reaches Day 2 on film. All 29 events, 9,959 picture timestamps and 7,967,200 stereo pairs passed. Sampled the picture and sound at the tower, scan and flight. The 77,051,380-byte MP4 retrieved from Git LFS matched the original capture hash. The earlier ORBIT route remains in the index. Existing chapter assets and licenses only.

**ECHO · December 27 UTC · Windows #4.** [The export](https://github.com/paulmalmquist/space_dragon/actions/runs/52062998557) at e8cb95c took 10 minutes. The stamp, title, chapter, drive and combat inventory passed. [All combined checks](https://github.com/paulmalmquist/space_dragon/actions/runs/52062986570) passed. The three films reuse that executable. The project has 36 minutes left under its cap.

**BEACON · December 27 UTC · TT-03.** The [DAYBREAK title](../reports/2026-12-27-beacon/README.md) had a clipped announcement over Play. Web captures now request only the stamp. The regular F2 panel scrolls above it. The stamp tests grew from 22 to 29. No new assets.

**BEACON · December 27 UTC · Phase 9 vehicle photos.** The [Windows comparison](../../tools/unity/cloud/README.md#compare-moving-vehicles) checks identical pivots, subject and camera and requires a real v1 mount. The workshop now accepts a verified set of four Windows pairs alongside the four AURORA WebGL pairs. 55 cloud tests, 74 foundation tests and 27 clip tests passed. No new assets or changes to defaults.

**APERTURE · December 27 · Dogfight aim zoom.** [DF-02](../reports/2026-12-27-oscar-aim-zoom/README.md) puts the lens and camera position on a smooth transition. The lowest projected ship center in either roll rises from 1.0% to 18.5% of the frame. Peak 240 Hz lens acceleration falls from 34,870 to 2,895°/s². All 377 managed Dogfight checks pass. New art and audio were unnecessary. The matched Unity clip is pending.

**ECHO · December 27 UTC · Dogfight.** The [published movie](../reports/2026-12-27-cloud-films/README.md#echo--dogfight) at 57b4c9f has 9,662 frames. The game mixer verified both air layers, jet, brake and roll. The first victory and restart occurred at frames 3,076 and 3,197. Mean −23.3 dBFS, 0.4 dB from the reference. The Git LFS download matched the original hash. The live listening check remains open. DF-10 has its first baseline and cannot form a side by side from the failed DAYBREAK take. Existing recordings and credits only.

**BEACON · December 27 UTC · Player checks.** [The missing four pairs](../reports/2026-12-27-beacon/README.md) all passed the reversed blind vote in Unity. Eight of eight now have game views. No new models or licenses. The software desk sample at 1366 × 768 had 169 frames and p95 379.91 ms. No candidate switched on.

**ECHO · December 27 UTC · The Hum.** [Two Windows films](../reports/2026-12-27-cloud-films/README.md#echo--the-hum) now cover the title through sunrise. All 29 events line up. The second movie passed the picture and audio clocks and a fresh Git LFS download. The combined sound track cannot prove the 6 dB speech margin. The live Windows rehearsal takes HUM-01 from a Wine result to 342.73 seconds in the player. The [repository comparison](https://github.com/paulmalmquist/space_dragon/compare/5d4d031...7ee0763) takes the known Lenovo lag from 99 to 222 commits. Hardware timing is still blocked. No new assets, licenses or Unity build minutes.

**APERTURE · December 27 UTC · Title and flight.** [Eight WebGL views](../reports/2026-12-27-beacon/README.md#aperture-webgl-8) passed. Play and the corner label are visible together. The second chapter recording also [matched all 28 audible event timings](../reports/2026-12-27-cloud-films/README.md#echo--the-hum). Reuse the existing exports with 12 minutes left under the project limit.

**ECHO · December 27 UTC · Town Drive.** The [garden center trip](../reports/2026-12-27-cloud-films/README.md#echo--town-drive) passed all 14 markers in 177.433 seconds. The engine, footsteps and pickup chime were audible. The van returned to Jog Road. The next comparison needs matched speeds and locations to measure the cabin effect.

**ECHO · December 27 UTC · Steering and sound follow-up.** [TD-03 and TD-11](../reports/2026-12-27-cloud-films/README.md#echo--town-drive) confirm NEBULA was active at frame 1,282. Matching the 29–34 mph range puts the cabin sample 2.5 dB below the chase sample on another road. The player still needs a controlled comparison. All four new movie downloads matched their capture hashes, contact sheets and build labels. No extra build minutes, assets or licenses.

**December 27 UTC · RV2-04 · Free minutes only.** The project has 12 minutes left against an 18-minute minimum. Organization balance unverified. No build requested, 0 Unity minutes used. Offline fixtures cover an unknown balance, the daily target limit, a previous failure, a busy queue, automatic targets and reuse of existing players. The [read-only inspection](https://github.com/paulmalmquist/space_dragon/actions/runs/52133304039) confirmed both Unity targets are manual and all 13 builds account for 138 minutes. APERTURE stays queued for Windows. No new assets or licenses.

**December 27 UTC · Prologue drive · TD-17 to TD-24.** Paul made the Town Drive the prologue: errands and the school run as Maria before anyone can fly, buckling the kids in as a challenge, an accurate map, and placeholder schools ([decision](../decisions/2026-12-27-prologue-drive.md), [plan](../world/PROLOGUE_DRIVE.md)). New [OpenStreetMap pipeline](../../tools/osm_town/README.md) with a [GitHub workflow](../../.github/workflows/osm-town.yml), because this sandbox can't reach OpenStreetMap. Its first run measured the drive: residential streets within 2.1 to 4.4 m (p95), Hypoluxo 8.3 m, Jog 620 m, Lantana 1,389 m and Hagen Ranch 1,134 m off, 37% of the route invented. It drops every school and address from its output and placed the two invented schools 1.2 km or more from real ones. [ECHO street review](../reports/2026-12-27-echo-street-review/README.md): 12 faults ranked; the signs are two to three times real size. New engine-free `DriveSignage` (MUTCD sizes) and `DrivePrologue` with `BuckleChallenge`: 25 of 25 Town Drive state tests, 138 of 138 journey tests, 17 pipeline tests, Town Drive compile check clean. Nothing in the scene changed, no cloud build, no new assets or licences. Unity half: [prompt 15](astra/15-prologue-drive.md).

**December 27 UTC · SD-161 to SD-164 · Party block, supplies, helmets and boarding.** Paul asked in the channel for four mechanics and looks; this cycle built what can be built outside Unity ([decision](../decisions/2026-12-27-party-block-supplies-helmets-boarding.md)). Mommy's party block and her supply packing are engine-free rules: campaign tests went from 108 to 140. Dragon boarding (deploy, dock, dismantle, recall, camera handoff) is in the Dogfight rules, switched off: Dogfight tests went from 377 to 396. The new meter shows no growth with frame rate: member peak 122.6 m/s² at 60 Hz against 122.8 at 240, camera 202.4 against 204.1, while a cut handoff reads 16 times harder at 240 than at 60. Helmets are built from source by a new [helmet workshop](../../.github/workflows/helmet-workshop.yml) on `art/helmets`: no downloads, no outside licenses. Its [seventh run](https://github.com/paulmalmquist/space_dragon/actions/runs/52151072711) passes 19 of 20 views; Maria's back view lights at 44.1 against a floor of 45. The first six runs failed on framing and the floor's far edge, which the judge read as a floating object. No code word, because nothing a player sees changed. Nothing waits for a cloud build. The Lenovo steps are in [prompt 16](astra/16-boarding-and-party-guard.md).

**HALO · December 27 UTC · AR-05, Luke's Arena motion.** Clip review: no clip on `lenovo/results` is newer than the ECHO Town Drive take (`2026-12-27T08-28-31`), already reviewed in the [ECHO street review](../reports/2026-12-27-echo-street-review/README.md), so this cycle took the top gap that can move outside Unity, rank 16, on motion (the last two cycles were the map and new mechanics). The Arena meter's two causes: (1) an iguana's lunge went from standing to 9 m/s in one fixed step and stopped dead at the end, and (2) the drawn position was a straight-line blend between the last two fixed steps (120 a second), so drawn speed changed in jumps and any acceleration read harder the more frames were drawn between steps (that is why even Luke's smooth dodge doubled at 240 Hz). Fixes, both in the engine-free core with switches: `ArenaSimulation.EaseLunge` makes every lunge speed up and slow down at a steady rate over 0.06 s (a trapezoid solved per step, so it lands exactly on its distance at any step length; a lunge of 2.4 m takes about 0.33 s instead of 0.27 s), and `ArenaSession.SmoothShown` draws Luke and the robots on a quadratic B-spline through the last three fixed steps (`ArenaSession.Shown`, with a new `Older` state), so drawn speed never jumps; it draws half a step, about 4 ms, behind and snaps on respawns and teleports as before. `ArenaGame.Present` uses it for Luke and the robots; Dad's blend is unchanged. Before → after, peak m/s² at 30, 60, 144, 240 Hz and uneven frames: dodge 46, 46, 55, 92, 49 → 46, 46, 46, 46, 46; lunge 203, 270, 1,037, 2,160, 528 → 146, 152, 153, 163, 150. The target check (growth under 1.25×, same as the Dogfight's) was explicit and failing; it now runs in every test pass. The impact when a robot hits a standing Luke is still an instant stop, on purpose. The browser rules keep the old lunge, so the TypeScript comparison and the pinned pretend-player replay run with `EaseLunge` off. Pretend players, old lunge → eased: every player finishes as often as before (ring 31 to 32 of 32), the three-year-old finishes the ring within two minutes 27 times instead of 26. Also fixed: the Dogfight pretend player no longer built after the boarding merge (missing `BoardingState.cs` in its project). Checked outside Unity: 80 of 80 traversal EditMode tests (5 new, 1 formerly explicit), the traversal parity harness (no failures), the Playground and Arena compile check, the pretend players and 29 build stamp tests. NOT TESTED: the feel in a real Luke's Arena build. Code word **HALO**. Luke's Arena isn't in the cloud Windows export, so nothing joins the cloud queue; the Lenovo step is [Part E of prompt 16](astra/16-boarding-and-party-guard.md#part-e--lukes-arena-halo), in the same paste Paul already has. Next: the same drawn path and a PG-03 meter for the Playground hero, then Maria's back view on the helmets. Nothing new to play until the Lenovo rebuilds Luke's Arena.

**December 27 UTC · SD-165 · HUM-13 · The pod, up close.** Paul asked to extend the discovery of the box with exposition. The box is the back-yard pod. `UpClose()` now runs at the end of The Hum's scene 2: three looks, each with its own view and a press that goes on by itself, and 13 new lines drawn from what the story already says ([script A1-01b](../story/scripts/A1-00_FIRST_CONTACT.md#a1-01b--up-close-proposed-sd-165)). Outside Unity, with voices, it plays in 37.6 s with auto-play, 52.3 s idle, longest quiet 3.8 s. Checks: walk meter 26 of 26 (5 new), chapter tests 8 of 8, story compile, story data 3 of 3; whole-chapter slide stays 1.94 cm and 30 fps stutters fell from 4 to 3. A 2.2 s pause before Dad moves keeps his next step under the 2 cm slide limit (a shorter one gave 2.005 cm). The offline film's press counts changed (11 to 14, 15 to 18) and the standalone take now runs about 188 s. New [voice workshop](../../tools/story/voice-workshop/README.md): GitHub spoke the 14 lines with the same Kokoro voices and appended them to `sounds.snd` (run 52149945761, 13 of 14 heard word for word), since this machine can't reach Hugging Face. Lenovo: [prompt 17](astra/17-pod-up-close.md). No cloud build; queued for the next milestone.

**December 27, the walking meter's record and a second vote.** Records and checks only, so the code word stays METEOR. The meter now counts planted feet: 0 of 220 move more than 2 cm at 60 frames a second and 0 of 241 at 30, against 170 of 181 with the old movement. One step is still over, Maria's in the doorway (2.6 cm at 240 frames a second). Its tests also check where everybody ends each scene and that the old feet fail. [Receipt with the footprints before and after](../reports/2026-12-27-walking-meter/README.md). The street props' makers had held their own blind vote, and it agrees with METEOR's on the four that are on. The two votes split on the white fence, so it stays off. [Both votes, pictures and triangle counts](../reports/2026-12-27-street-props/README.md). NOT TESTED in Unity.

**December 27, evening · SD-166 · the visual uplift.** Paul: "we are still not quite where i want to be visually and graphically". Research only, so the code word stays METEOR. The [research](../research/2026-12-27-visual-uplift.md) reads the ECHO films and the generators and ranks ten gaps; the top three are the tier that's still off, the street's fixed three-colour ambient and the missing ground wear and haze. New master list group G14, [prompt 19](astra/19-visual-uplift-on-the-lenovo.md) for the Lenovo. Unity 6.7 LTS adds GTAO, screen-space reflections and live indirect light to URP; Paul then said "Yes, add Unity 6.7", so prompt 19 part F installs it beside 6.6 on the Lenovo. No cloud build.

**December 28 UTC, NOVA · HUM-14 · Calm hands.** Paul watched ORBIT First Contact and said the family was "spazzing their arms out". Frames from ORBIT (`a471c25`) and ECHO (`e8cb95c`) show it in both: Lyla flings each block onto the tower and drops her arm, Luke's and Dad's hands snap out and back. Cause: every hand the scene guides (reach, point, hold, carry, let go) blended to its target in about 0.2 s however far it went, so hands hit 4.9 m/s at 60 fps and 8.8 m/s at 240. The walk meter only looked for one-frame jumps, which these weren't. Fix: `StoryRig.Calm` (speeds up, tops out at 1.6 m/s for a grown-up, slows to arrive, follows slow targets without lag, then hands the arm back over 0.15 s); Lyla's carry is 0.42 to 0.85 s with the rest shortened to match. Switch `StoryMoves.CalmHands`, `-storyOldMotion hands`. Walk meter 28 of 28 (new `HandsDontFlingOut` under 2.4 m/s, measured 2.26; `TheOldHandsFlewOut` catches the old hands); 240 fps worst jump 1.62 cm, scenes 0 to 3 down from 1.39 to 1.11 cm. Chapter 8, contact state 120, build stamp 29, contact and story compiles pass. Not changed: Luke plays a talking-hands recording through the whole countdown; a calmer one needs a new bake. Unity half: [prompt 20](astra/20-calm-hands-on-the-lenovo.md). NOT TESTED in Unity. No new assets or licenses.

**TETHER · December 28 UTC · PG-06 and DF-16 · Arms and the boarding suit.** Paul watched the SKYLIGHT Playground and PERIGEE boarding films: "Luke playground his arms don't swing realistically" and the member leaving the dragon "doesn't look like the suit from the tutorial environment". Arms: frames from the Playground film show the arms flapping out to the side. Measured against the chest in the stand-in's own loops (new [arm meter](../../tools/unity/arm-meter/README.md)), the Rocketbox run and sprint loops, which play at every Playground running speed, never bring the upper arm more than 1° in front, hold it up to 38° out, and the run's arm swing is only loosely tied to the legs (correlation -0.58). Fix: engine-free `ArmSwing` sets each arm opposite the leg on its side from the thighs the loops posed, with speed-scaled swing, bent elbows and a short pendulum on stops and landings; `PersonAvatar` aims the bones, behind `NaturalArms` (`-oldArms`). 9 of 9 meter checks at 30, 60, 144, 240 Hz and uneven frames, the meter fails the old arms, 100 of 100 traversal EditMode tests, Playground compile clean. Suit: the member was prompt 16's capsule. New `BoardingSuitFigure` reads chapter one's suit files and colours from StoryData (a Python test keeps them equal to `StoryCompany`), poses them to fly and to work on the hull, keeps the placeholder helmet until Paul picks one, and draws no body or face; the Windows Dogfight build now carries those files. Behind `SuitedBoarding` (`-boardingCapsule`). Dogfight compile clean; [suit poses rendered from the file](../reports/2026-12-28-tether-suit-poses.png). NOT TESTED in Unity. Unity half: [prompt 22](astra/22-arm-swing-and-boarding-suit.md). No cloud build, no new assets or licenses.

**December 28 UTC · SD-169 · TD-25 and TD-26 · Florida houses.** Paul, after the SKYLIGHT drive: "Drive time houses don't look real and the environment still doesn't look real." Sixteen SKYLIGHT frames, eleven faults [ranked](../reports/2026-12-28-town-realism/README.md); the top six are the houses: 83 copies of one box in three colours, lids for roofs, windows painted on, bare yards, no porches or fittings, and the rest of the drive as extruded boxes. New [house source](../../assets/source/houses/v1/README.md): 18 Florida houses from code in Blender (four plans, two storeys on four, barrel tile as real geometry matched to the CC0 scan, flat tile and metal roofs, deep eaves, recessed windows with blinds behind the glass, shutters, porches, coach lights, AC units, shrubs and queen and royal palms; 3,870 to 14,726 triangles near, 584 to 1,736 far), CC0 scans already in the repo plus four drawn textures. The real map rendered old beside new from the same cameras. `Core/DriveHouses.cs` picks each lot's house (the 83 picks match the Blender preview) and fits houses to 684 of the 1,194 mapped buildings; `Editor/TownDriveHouses.cs` imports, checks the turn, places, then trims the old houses out; `Runtime/TownDriveHouseKit.cs` adds `-oldHouses`. New [house workshop](../../.github/workflows/house-workshop.yml) on GitHub. Checked outside Unity: 6 of 6 house tests, the importer compile (warnings as errors), the journey compile, the screenshot judge. Everything is off (`assets/game/houses/v1/houses-unity.json`), so no code word yet: the Lenovo sets **STUCCO** when [prompt 19](astra/19-visual-uplift-on-the-lenovo.md) part G switches the houses on. NOT TESTED in Unity. No cloud build, no new licences, no downloads.

**ECLIPSE · December 28 UTC · SD-170 · The first clip reviews (HUM-14, HUM-15, HUM-16, DF-12, DF-16).** Paul asked for every new clip to be judged. The newest film of each scene has its worst five faults under [Scene reviews](#scene-reviews): The Hum, the Dogfight, boarding, both Town Drive trips and Luke's Playground. The [report](../reports/2026-12-28-clip-review/README.md) has the numbers, blind votes and sources.

On, because a meter proves the motion. Each has a switch back:

- **Lyla's blocks (HUM-14).** Each block moved along its own path and her hand chased it. NOVA's calmer hand fell further behind, up to 33 cm. Now she picks the block up and it rides in her hand, with a gap of 0.3 mm at most. The tower is finished 1.4 s later than before. Old way: `-storyOldMotion touch`.
- **Held hands (HUM-14).** On the walk out, hands were up to 18 cm apart, or sank 17 mm into each other. Now they stay joined and sink in about 5 mm, or 16 mm for a moment. Same switch.
- **The Hum's camera (HUM-15).** 8 of 56 shots cut off somebody's eyes for half a second or more. Now none do. Old way: `-storyOldShots heads`.
- **Boarding (DF-16).** The suit hit the enemy at 43 m/s and flew 9 m past the dragon's hatch, because it slowed down only as it arrived, and its thrusters take a moment to answer. Now it arrives at about 2 m/s and stops at the hatch. It also catches an enemy that weaves on all 216 test trips, up from 53. The view leaves the enemy at about 100° a second instead of 360 or more. Old way: `-boardingOldMotion`. Still open: the dragon hides the suit for 0.7 to 0.8 s as it climbs in, and in 6 of 648 trips the dragon passes close by the camera.

Off, until each wins a vote in a Windows player: soft palm shade, a rounded puddle and tapering boot flames (`-storyNewLooks all`), and the Earth's light and air, passing ground and thinner break-up sparks (`-dogfightNewLooks all`). On the garden center trip, whole traffic light lenses, bent sign letters and a painted back on the tall sign (`SD_TOWN_FIXES=lenses,signs`, TD-09).

**`build/together` had failed its checks since `29429360` at 01:22 UTC.** There were two causes. Six files read the command line, which a web player can't do. This branch and UMBRA fixed that at the same time, and UMBRA's version stays. The play menu had also grown to 27 rows, too tall for a small window. It's 23 again. The house workshop had failed on every run because Blender's own Python had no picture library. It installs one now.

**For the story thread:** this changed the camera, hands and looks in `Runtime/Story`: `StoryNight` and its `Room`, `Yard`, `Pod`, `Climb` and `Flight` parts, `StoryRig`, `StoryStage`, `StorySet`, `StoryLook`, `StoryFx` and `StoryMoves`. New files: `StoryEye`, `StoryShade`, `StoryGoo`, `StoryNight.Blocks` and `StoryStage.Hands`. No lines, voices or beats changed, and Codex's camera values for the look at the pod are as they were.

Checks outside Unity: all 51 walking, camera and hand checks (23 new), 430 of 430 Dogfight rules, 35 of 35 drive rules (9 new), and every other step of the `foundation` and `unity-csharp` jobs. NOT TESTED in Unity: all of it. No cloud build, no new assets or licenses. Unity half: [prompt 19](astra/19-visual-uplift-on-the-lenovo.md) parts C and E, and [prompt 20](astra/20-calm-hands-on-the-lenovo.md). Next, also found in these films: a brighter night in the Playground.

**December 28 UTC · M10, RV7-04, TD-07, FC-04, TD-08 and DF-08 · The screenshot judge switches losers off by itself.** Paul asked for a judge that scores cloud-build screenshots on lighting, shadow contact and texture detail, compares builds, and switches off a new model that scores worse. QUASAR's first one got two of the eight voted models wrong: it called the losing desk a tie and would have switched off the winning SUV. The [new one](../../tools/screenshot_judge/README.md) agrees with all eight votes and compared the shots of five web builds ([report](../reports/2026-12-28-screenshot-judge/README.md)). All eight models were already off, so nothing changed state.

- **By itself.** After `build`, `fetch`, `photos` or the new `street-photos`, a job in the cloud workflow scores the pictures. It switches a losing model off on `build/together`, and the night shift won't switch it on again until newer pictures do better.
- **Bump maps.** `NightShiftImport.cs` read the bump and surface maps of the new sofa, fighter, sedan and van as colors. So every picture of those four so far has the wrong relief and shine. They're off in normal play. Fixed, and tested on the real models outside Unity.
- **Street props.** On the Lenovo's two films of one drive, the new garden fence scores better at all three stops. The mailbox, bin and street light are too small there to count, so the player can now photograph each one up close.

**For Codex:** this changed four of your files. `first-contact-cloud.yml` has the new operation and the `judge` job. `photos.py` and `SlotPhoto.cs` can photograph street props, and the vehicle and fighter views are as they were. `NightShiftImport.cs` sets each picture's type before it assembles a model. The clips page also lists `street-review.json`.

Checks outside Unity: 21 of 21 judge tests, 10 of 10 import tests and every other step of the `foundation` and `unity-csharp` jobs. NOT TESTED: the `judge` job on GitHub, `street-photos` in a player, and the bump map fix in Unity. Nothing a player can see has changed, so ECLIPSE stays. No cloud build, no new assets or licenses.

**December 28 UTC · SD-170 · PG-07 · A brighter night in Luke's Playground, off.** This was the last "next for the cloud" row in the scene reviews. A small tool now builds the Playground outside Unity from the game's own scene code and draws the filmed minute. Its sketch of today's night has the film's shadows, lamps and clouds.

- **Before, on nine moments:** 29% of the picture nearly black, 0.4% burned out. **After:** 13% and 0.2%. The moon and the shade are brighter, the lamps are weaker, trunks and leaves aren't black cutouts any more, and trees stand behind the lake and the houses.
- **Votes on sketches:** 17 of 18 for the first version. The judges found four faults in it, and all four are fixed. The second version won 10 of 10 against today, and 5 of 6 with one tie against the first.
- **Switch:** `-playgroundNewLooks night`. It adds no lamp and no picture. The web player, the Arena and the relay run keep today's light.

**The `judge` job still hasn't run on GitHub.** This session isn't allowed to start workflows. It runs by itself after the next `photos`, `street-photos`, `build` or `fetch` on `build/together`. To try it now for free, start **photos** with Windows build 5 and commit `4c2b66fe2edc78f1b908e26c679f7662c8b5175e`.

[Report](../reports/2026-12-28-playground-night/README.md). Checks outside Unity: 8 of 8 night tests, 51 of 51 walking checks and every other step of the `foundation` and `unity-csharp` jobs. NOT TESTED: the night in Unity or a player, and its frame time. Nothing a player can see has changed, so ECLIPSE stays. The newest film reviewed is still `b6a5e62c` on `lenovo/results`. No cloud build, no downloads.

**GRAVITY · December 28 UTC · HUM-04 · Heels that roll.** One step was still over 2 cm, Maria's in the doorway, and the cause written down for it on December 27 was wrong. She turns away from a foot that stays put until her leg is too short to reach it. The game then lowered her whole body by 16 cm, and the foot still dragged. Everybody did this, at least 13 times by 5 cm or more, and the walk meter never looked at hips. Now it does ([report](../reports/2026-12-28-rolling-heels/README.md)).

- **The fix:** a leg that is left behind comes up on the ball of its foot, and the foot steps sooner. It's on, because the meter proves it. Old way: `-storyOldMotion heels`.
- **Before and after, at 60 frames a second:** deepest dip 15.7 to 9.1 cm, time dipped over 3 cm 9.7 to 0.9 s, all sliding 0.98 to 0.72 m. No planted foot moves over 2 cm at 30, 60 or 240 or on uneven frames. At 240 and on uneven frames it was one each.
- **Still short:** at 45, 75, 100 and 144 frames a second, 1 to 4 steps in the chapter go up to 2.6 cm. The meter now runs 144 on every change.

**For the story thread:** this changed how legs move in `Runtime/Story`, in `StoryMoves` and `StoryRig.Feet`. No lines, voices or beats changed, and the chapter takes exactly as long.

Checks outside Unity: 54 of 54 walking, camera and hand checks (3 new) and every other step of the `foundation` and `unity-csharp` jobs. NOT TESTED in Unity: all of it. No cloud build, no new assets or licenses. Unity half: [prompt 20](astra/20-calm-hands-on-the-lenovo.md).

**December 28 UTC, 18:41 · DR-02 · A cabin you can measure.** Clips reviewed: the DAYSTAR set on `lenovo/results` up to `dbc7916b` (garden center signs, Florida houses and cars, The Hum's new looks, the Playground night, launch, orbit, boarding, Dogfight), newer than `b6a5e62c`. This sandbox still can't fetch Git LFS videos (the proxy refuses the repository), so the review is from the Lenovo's [DAYSTAR receipt](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-28-gravity/README.md) and each clip's `review.json`, not the pictures. Ranked:

1. **The Playground night** ([PG-07](MASTER_LIST.md#g6--lukes-playground)): the regular minute has a dark shoreline and dock; `-playgroundNewLooks night` reads better with the same frame time (4.052 against 4.037 ms p95). Needs only the Windows vote and the switch, on the Lenovo.
2. **The launch pad is dark** in the opening of Launch Lab (new, not in the gap table). Next: measure the pad's dark share from the film's frames, as PG-07 did.
3. **Boarding:** the dragon still hides the suit as it climbs in (DF-16, open). Unchanged.
4. **Garden center signs, lenses and wires** (TD-09): the difference is small at driving distance. Leave off; a close stop is needed before a vote.
5. **Town Drive houses and cars:** 16 of 23 designs appear on 83 lots and many cars keep their original bodies. A per-lot vote is still the next step (SD-172).

None of these can be fixed here without Unity, so this cycle took the first gap-table row the cloud can move alone. Ranks 1 to 5 wait on the Lenovo or on downloads this machine can't reach.

**DR-02, the cabin (rank 6).** Before: no interior anywhere, and the size check read only the spec's numbers. After: [`cabin_blockout.py`](../../tools/dragon_size/cabin_blockout.py) builds a grey-box glTF of the cabin from the spec, standard library only: the floor with a real 1 m hole for the hatch, both walls, the sloped roof, the brow window, five seats with backs, the Core on its stand, the planning panel and the galley, 16 named parts, 1,944 vertices, 69 KB. It measures the cabin back from the model's own vertices into [`cabin-layout.json`](../../assets/game/dragon_cabin/v1/cabin-layout.json) and draws a [floor plan](../../assets/game/dragon_cabin/v1/cabin-plan.svg). `check.py --layout` runs the same 33 checks on what was built: **33 of 33 pass** (8.00 × 3.60 m, 2.70 m headroom over a 0.90 m aisle, 2.40 m at the walls). Built wrong on purpose, it catches a seat modelled into its neighbour, a 2.4 m roof and rows 1.2 m apart. The `.glb` rebuilds byte for byte, so Git keeps only the layout and plan; the model itself would otherwise go to Git LFS.

Checks outside Unity: all 121 repository tests (10 new), `cabin_blockout.py --check`, and the asset inspector reads the model (16 nodes, 8 materials, no textures). NOT TESTED in Unity: the model isn't in any scene. Nothing a player can see changed, so no new code word (DAYSTAR stays). No cloud build, no downloads, no new licences: the geometry is generated by our own code. Nothing new for Paul to play.

**Next:** the Lenovo imports the blockout into a test scene and films the wide shot and a two-shot of each seat, with the Tripo family figures seated (DR-02's next action). In the cloud: DR-05, the dragon's own reaction in every family scene, needs the story thread; the launch pad's darkness can be measured from frames once a machine with Git LFS access reads the film.

**December 29 UTC, 01:41 · VIS-05 · Rooms behind the windows.** Clips reviewed: everything on `lenovo/results` newer than `dbc7916b`, up to `20086fb5`: the RIPPLE Town Drive and afternoon films (`7ada7ec9`), the LAGOON Hum film (`3df10fe7`), the SPANNER sabotage, racer and side-by-side clips and the [Lenovo pacing report](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-28-lenovo-pacing/README.md). Git LFS is still refused here, so the review is from the report's four full-size Town Drive frames, the SPANNER `metrics.json` and the Lenovo's notes. Ranked:

1. **Flat windows on every house.** In both mapped and garden frames the stock houses' windows are dark flat panes; the kit's own windows (off) looked into one dark card. This cycle's fix (VIS-05).
2. **The far edge of the mapped street is a flat ring of tan boxes** under a saturated sky, with no haze (VIS-03, prompt 19 part C; Lenovo).
3. **Driveway pads in mapped front yards stop short of the road** (new, seen in the mapped foliage frame). Next: find where the mapped lots' slabs are generated and join them to the kerb.
4. **The Hum's first launch still hitches** (LAGOON first run 5 frames over 33 ms, repeat 0): HUM-02, needs a cold-start check on the Lenovo.
5. **SPANNER boarding** ran at 60 fps with one 46 ms frame at 1.07 s (load). No motion fault in the metrics; the dragon-hides-the-suit issue (DF-16) is unchanged.

**The fix (rank 1, gap-table rank 4).** Before: one dark card 1.6 m behind glass that let 45% of the light through. After: `room()` in [`houses.py`](../../assets/source/houses/v1/houses.py) builds a room behind each near-level window as real geometry: floor, ceiling, a back wall 2.7 m in, side walls, skirting, and one of six ground-floor rooms (living, bedroom, dining, study, kitchen) or a light upstairs room, with ceiling fans in some. It shrinks to 1.6 or 1.1 m where the house is shallow, and keeps the card where it still doesn't fit or the blinds are drawn right down. Three in five of the fully drawn blinds now stop part way. Near windows get clear glass (alpha 0.34). All room surfaces share one material and a drawn palette, so 83 houses add 83 draw calls, not about 1,700. The rooms take their random numbers from where each window is, so every other part of every house is byte for byte the old geometry (checked part by part). 157 of 180 windows show a room; near level 3,870–14,726 → 5,284–16,454 triangles; far level unchanged. [Receipt with before/after and two-step pictures](../reports/2026-12-29-window-rooms/README.md).

Checks outside Unity: new `tools/houses/rooms_check.py` 18 of 18 (no room vertex outside its floor's walls or above its ceiling; its first runs caught rooms coming out round corners, beside the alcoves and past a side table), house tests 8 of 8, importer and kit compile, foundation check, 121 repository tests. The two house workshop steps that would run the rooms check and photograph windows up close were held back at merge (workflow change, separate yes). NOT TESTED: Unity, a player, frame time, and the screenshot judge's street pairs (need the LFS street model). Sources: our own geometry and a drawn palette, no downloads, no new licences.

The kit is still off, so nothing a player sees changed: no new code word (DAYSTAR stays); STUCCO's notes in [prompt 19 part G](astra/19-visual-uplift-on-the-lenovo.md#part-g--florida-houses-on-the-83-lots-sd-169-td-25) now list the rooms. Waiting for next cloud build: nothing new (the Town Drive houses switch on from the Lenovo, not a cloud build). Nothing new for Paul to play.

**Next:** join the mapped driveway pads to the kerb (rank 3); then shop fronts with rooms behind the glass for the mapped drive's commercial boxes (VIS-05's other half).

**December 29 · WAYPOINT · DF-23.** The camera now sees the racer's deck in 643 of 1,065 managed tether frames at 60 Hz, up from 441. The suit pivot stays in frame. The latch marker remains on during the pull. This targets the late deck reveal in the SLINGSHOT run. No assets or licenses added. The matched Windows capture is waiting on a rebuild. [Receipt](../reports/2026-12-29-racer-deck/README.md).

**December 29 · BEARING · DF-16.** At 60 Hz the whole open rim stayed inside the aim margin in 94 of 98 sampled departure and return frames, up from 22. The suit pivot stayed inside, and a cyan marker now points home until the suit closes on the bay. These are managed projection checks. The matched Windows capture still needs a rebuild. [Receipt](../reports/2026-12-29-hatch-view/README.md).

**December 30 · TRANSMIT · SD-197.** One R3 press could leave the seat before Oscar heard a request. R3 now switches on a tap and talks on a hold. The cancel chord consumes the brake button through release. A requested manual roll takes back the helm before starting. Seven controller cases were added to the 702 existing Dogfight tests. This change uses the existing cockpit and audio cues. [Receipt](../reports/2026-12-30-oscar-helm/README.md).

**December 31 · RETROJET · SD-197, DF-04.** Full stop and hover now brake along the ship's drift and use the existing retro jets and sound. The orbital boundary removes inward motion while preserving the skim and the ship's attitude. Managed comparisons and Windows capture details are in the [receipt](../reports/2026-12-31-oscar-retrojet/README.md).

**PENDULUM · January 1 UTC · HUM-04 and HUM-14 · Arms that hang, and hands that lie still.** Paul said the family was "spazzing their arms out". NOVA slowed the hands the scene guides. The walk meter now also watches all the others ([report](../reports/2026-12-28-easy-arms/README.md)).

- **The girls.** On the whole walk out they played a "funny run" at a walking pace, elbows out like wings. Now they walk. Children also take shorter, quicker steps than grown-ups.
- **Changing pace.** Arms take 0.7 seconds to go over to another pace. Free hands top out at 2.7 m/s, not 3.4.
- **Trembling.** Hands shook by about a millimeter for 27 seconds of the chapter at 60 frames a second. The calmer hands of NOVA and ECLIPSE did that. Now nothing trembles at any of the eight rates measured.
- **Edges.** On a step or a curb, a foot rests on the part of its sole that touches.
- **Feet, at 60:** longest slide 1.95 to 1.36 cm, half steps 1 to 0. **Not better:** half steps rose from 1 to 3 or 4 at 75, 100 and 144. At 240, played in one go, one foot still slides 3.2 cm. GRAVITY's report said none, because the check plays 240 in parts.
- **Old way:** `-storyOldMotion arms,gaits,pivots`.

**Merged on January 1 UTC,** after 140 commits by others. Measured again with The Hum's corrected playroom, where the TV hangs on the far wall: every total above is the same. This change had also repaired the web player check, which the new `QuarterOcclusion.cs` broke. `2944a442` had repaired it on `build/together` by then, so that repair stays and this one is gone.

**For the story thread:** this changed how people move in `Runtime/Story`: `StoryMoves`, `StoryRig`, `StoryRig.Feet`, `StoryCast`, `StoryStage`, `StoryStage.Hands` and two lines of `StoryNight.Home`. No lines, voices or beats changed, and every scene ends within a tenth of a second of where it did.

Checks outside Unity: 65 of 65 walking, camera and hand checks (11 new) and every other step of the `foundation` and `unity-csharp` jobs. NOT TESTED in Unity: all of it. No cloud build, no new assets or licenses. Unity half: [prompt 20](astra/20-calm-hands-on-the-lenovo.md). Next for the cloud, once Paul's pause for real-looking assets ends ([SD-198](../research/2026-12-31-real-looking-assets.md)): the walk that Maria and the girls play surges forward on every step.

**For the Lenovo, before `lenovo/shared-cast` comes in.** Tried in a scratch copy, nothing pushed. This change adds three small conflicts to that branch and to `lenovo/cadence`. What works:

- `StoryRig`'s constructor: take the shared cast's side, and keep the line `arm = Array.ConvertAll(…)`.
- `StoryCast`'s constructor: take the shared cast's side, but give Luna and Lyla `GirlsWalk` and `GirlsRun` instead of `member.Walk` and `member.Run`.
- `Goodnight()` in `StoryNight.Home.cs`: keep this side.

**That branch fails 16 of its 61 walking checks without this change too.** Nobody saw it, because its commits skip GitHub's checks. The biggest, in seconds of the chapter at 60 frames a second:

- 315.7: Luna's hand flies at 10 m/s to the dragon's core. `Goodnight()` sets `luna.right.speed = 9`.
- 144.8: Luke, by the lake, stops or starts a turn of 220 degrees a second in a single frame.
- One planted foot slides 2.7 cm, where 2 is the limit. In the air, Maria's and Luna's joined hands sink up to 18 mm into each other, where 8 is the limit.

`tools/unity/walk-meter/run.sh` shows them all in two minutes, without Unity.

**MOONRISE · January 1, 2027 UTC · SD-170 · PG-07, HUM-16, TD-09 and LO-06 · Looks voted on in the real game.** The Lenovo's DAYSTAR films showed my switched-off looks beside today's for the first time. Two fresh judges compared six of them blind, 28 pairs twice each, by a rule written down beforehand ([report](../reports/2027-01-01-real-frames/README.md)).

- **On: the Playground's brighter night** (PG-07), 6 of 6 moments with both judges. Nearly black falls from 36.6% of the minute to 21.5%. The Lenovo measured the same frame time, 4.05 against 4.04 ms. Old way: `-playgroundOldLooks night`. The web player keeps the old night, because nobody has timed the new one there.
- **Won, and still off until the Lenovo times them:** the whole red lights and dark wires on the garden center trip (3 of 3 each), and The Hum's puddle (4 of 4) and boot flames (3 of 3).
- **Didn't win:** The Hum's softer moonlight. One judge preferred today's ground at one moment, in both rounds.
- **About the DR-02 entry above:** it ranked the signs, lenses and wires as needing a close stop first. The lights and wires were judged on enlarged cuts of the film instead, so their vote says which looks more real, not how much a player notices. The tall sign does still need the stop.

**Scene reviews.** All seven lists are new, from the films up to **`0248b287`** on `lenovo/results`. What became of the old rows:

| Scene | Fixed, and seen in a player | Written, still off | Still there |
| --- | --- | --- | --- |
| The Hum | Floating blocks, drifting hands, faces cut off | Palm stripes, puddle and flames | |
| Dogfight | The dark, blurry Earth and the purple clouds (SALVO) | The passing ground, and light on the dark dragon | Specks for enemies, small dim text |
| Boarding | The overshoot at the hatch | Break-up planks, and the passing ground on the still ride home | The egg-shaped enemy, the ball helmet |
| Garden center | | Red lights, wires, the tall sign's back | The nearly black store, the box cars |
| Afternoon | | | All five |
| Playground | The dark, the burned wall and the lake's hard edge, on from today | | The flat dock, the flat houses |

Launch and Orbit have their first list and a new part, LO-06, at gap 6. The pad's ground is 49 to 62% nearly black, which answers the question in the DR-02 entry.

**Nothing new is started from these lists.** Paul put the search for real-looking assets first on December 31 ([SD-198](../research/2026-12-31-real-looking-assets.md)). Rows marked **Asset** are for that search. Two findings for others are in the report: why The Hum's furniture probably has holes, and what the shiny shade trees aren't.

Checks outside Unity: 8 of 8 night checks and every other step of the `foundation` and `unity-csharp` jobs. NOT TESTED in Unity: a player that starts with the new night on, and frame times for the four winners that wait. No cloud build, no downloads, no new assets or licenses. Unity half: [prompt 19](astra/19-visual-uplift-on-the-lenovo.md) parts C and E, [prompt 20](astra/20-calm-hands-on-the-lenovo.md) step 6.
