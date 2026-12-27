# Prompts for Astra 6.3

**Tracking:** SD-150 to SD-154 · [the plan behind them](../STORY_AND_LEVEL_TESTS.md) · updated December 25, 2026

**To send one:** start a new Codex thread on this repo and paste its line. Pasting the whole file works too.

**Send these next. 1 and 10 can run at the same time, and 11 follows 1 on the Lenovo.**

| # | Paste this | Where to start it | When |
| --- | --- | --- | --- |
| 12 | `Read docs/plans/astra/12-play-the-first-night.md on build/together and do it.` | The Lenovo, **Local**, in whatever thread is running | First. A thread that reads this page can start without being told |
| 1 | `Read docs/plans/astra/1-get-it-playable.md on main and do it.` | The Lenovo, in the Codex app, with **Local** selected | Now. Leave the laptop plugged in and awake |
| 10 | `Read docs/plans/astra/10-the-front-door.md on main and do it.` | Cloud | Now. It replaces "keep building" |
| 11 | `Read docs/plans/astra/11-photoreal-on-the-lenovo.md on build/together and do it.` | The Lenovo, **Local**, in the same thread as 1 | Right after prompt 1. Paul asked for it on December 25 |
| 13 | `Read docs/plans/astra/13-build-clip-on-the-lenovo.md on build/together and do it.` | The Lenovo, **Local**, in the thread that rebuilt the Dogfight | After every Dogfight rebuild. Paul said yes on December 26 |
| 14 | `Read docs/plans/astra/14-hear-the-recorded-flight.md on build/together and do it.` | The Lenovo, **Local**, in the same thread | With the next Dogfight rebuild. Paul asked for recorded sound on December 26 |
| 15 | `Read docs/plans/astra/15-prologue-drive.md on build/together and do it.` | The Lenovo, **Local** | Next Town Drive session. Paul made the drive the prologue on December 27 |
| 16 | `Read docs/plans/astra/16-boarding-and-party-guard.md on build/together and do it.` | The Lenovo, **Local** | With the next Dogfight rebuild. Paul asked for boarding, Mommy's party block and helmets on December 27 |
| 17 | `Read docs/plans/astra/17-pod-up-close.md on build/together and do it.` | The Lenovo, **Local** | Next First Contact session, once the voice workshop has spoken the new lines. Paul asked to extend the pod discovery on December 27 |

**Retired December 27 (master list D13):** prompts 2 to 6. Prompt 6 is never to be run.

**These wait for something.**

| # | Paste this | Where to start it | When |
| --- | --- | --- | --- |
| 7 | `Read docs/plans/astra/7-night-watch.md on main and do it.` | The Lenovo, **Local** | After Paul plays the scenes from prompt 1 and says go |
| 8 | `Read docs/plans/astra/8-asset-night-shift.md on main and do it.` | Cloud | Part one is done. Part two after prompt 9 |
| 9 | `Read docs/plans/astra/9-unity-in-the-cloud.md on build/together and do it.` | Cloud | After [Paul's Unity setup](9-unity-in-the-cloud.md#pauls-setup-once) |

**Done:** [2, toy box one](2-toy-box-one.md) · [3, pretend players](3-pretend-players.md) · [4, cold readers](4-cold-readers.md) · [5, the story's memory](5-story-memory.md)

**Local matters for 1 and 7.** Only the Lenovo has Unity, so a cloud thread can't open the game.

## Where finished work goes

Eight finished branches were waiting side by side, and nobody could play any of them. From December 25, there's one place for finished work:

| Branch | What's in it | Who moves it |
| --- | --- | --- |
| `build/together` | Everything finished, passing every check that doesn't need Unity | Whoever finishes something, by merging it in |
| `integrate/story-to-build` | The last version that Unity built on the Lenovo | Only a run on the Lenovo |
| `main` | The plans, the story and these prompts | Paul, and agents for documents and tools |

## Rules every prompt shares

[AGENTS.md](../../../AGENTS.md) still governs. These are the parts that matter most here.

**Starting**

- Fetch first. Make your branch from `origin/build/together`. It has the game, and it already has main. (Prompt 1 works on `integrate/story-to-build` itself.)
- If the idea ledger conflicts in a merge, keep every row and use main's next unused ID.
- **When your work is done and every check passes, merge it into `build/together` and push.** Merge, never force. If a check fails there, fix it or take your merge back out the same day. Anything that changes how the game plays or looks beyond what the prompt asks for goes in switched off, and Paul picks. `main`, releases and publishing stay his.
- **Save as you go.** Push a short result after each piece of work. A whole evening on the Lenovo was lost from view because its report was saved for last.
- **Don't polish what nobody has played.** Fix a scene when it blocks something, or when Paul or the kids got stuck. Otherwise take the next prompt. **Exception from December 25:** Paul asked for quality first, so look and motion work on existing scenes goes ahead under [the quality loop](../quality-loop.md). New story and levels still wait for him.
- Other prompts may be running. Leave the inbox, the ledger, the order of operations, status, roadmap and story files alone, and list what should change in your receipt under "Tracking updates."

**Limits**

- No fail state, no punishing timers, and nothing that has to be read.
- No family likeness, photos or voices in anything playable. Nobody is hurt, and weapons only ever strike the gold.
- Never record the kids' voices or faces, and never upload or commit anything about them. Play notes stay on the family's computer.
- No purchases, new outside services, deployments or force-pushes. One Unity Editor at a time.
- **Unity cloud builds follow the [cloud build budget](../quality-loop.md#cloud-build-budget)** (Paul, December 27: "don't build as often"). Fix compile errors locally or on the Lenovo first, never by rebuilding in the cloud. Batch changes and start one build per milestone, at most one per target a day, only on free minutes. Never buy minutes or change the dashboard.
- No franchise names, moves, costumes or sounds.
- The story belongs to Paul. If an idea would change it, say so in your receipt and leave the story as it is.

**Judgment**

- The goal and the checks are fixed. The approach is yours.
- If you think a different result would serve the goal better, ask Paul before you switch to it.
- If something blocks part of the job, finish the rest and say plainly what's missing and why.

**Reporting**

- Paul usually reads on his phone. Keep the message under 150 words: does it work, the one thing to open or read and how, what surprised you, and what hasn't been tested.
- Put the detail in a receipt at `docs/reports/<date>-<short-name>/README.md`, using the words IMPLEMENTED, VERIFIED, REVIEWED and NOT TESTED exactly as [the quality gates](../../engineering/QUALITY_GATES.md) define them.
- Programs and AI readers aren't playtests. Never report them as one.
