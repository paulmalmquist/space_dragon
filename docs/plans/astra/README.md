# Prompts for Astra 6.3

**Tracking:** SD-150 to SD-152 · [the plan behind them](../STORY_AND_LEVEL_TESTS.md) · December 24, 2026

**To send one:** start a new Codex thread on this repo and paste its line. Pasting the whole file works too.

| # | Paste this | Where to start it | When |
| --- | --- | --- | --- |
| 1 | `Read docs/plans/astra/1-get-it-playable.md on main and do it.` | The Lenovo, in the Codex app, with **Local** selected | Now |
| 2 | `Read docs/plans/astra/2-toy-box-one.md on main and do it.` | Cloud | Now |
| 3 | `Read docs/plans/astra/3-pretend-players.md on main and do it.` | Cloud | Now |
| 4 | `Read docs/plans/astra/4-cold-readers.md on main and do it.` | Cloud | Now |
| 5 | `Read docs/plans/astra/5-story-memory.md on main and do it.` | Cloud | Now |
| 6 | `Read docs/plans/astra/6-toy-box-two.md on main and do it.` | Cloud | After the family plays toy box one |
| 7 | `Read docs/plans/astra/7-night-watch.md on main and do it.` | The Lenovo, **Local** | After Paul plays the scenes from prompt 1 and says go |
| 8 | `Read docs/plans/astra/8-asset-night-shift.md on main and do it.` | Cloud | Part one is done. Part two after prompt 9 |
| 9 | `Read docs/plans/astra/9-unity-in-the-cloud.md on main and do it.` | Cloud | After [Paul's Unity setup](9-unity-in-the-cloud.md#pauls-setup-once) |

Prompts 1 to 5 can run at the same time. They work in different folders and on different branches.

**Local matters for 1 and 7.** The last Unity run started on a cloud machine with no Unity on it, so nothing could be opened.

## Rules every prompt shares

[AGENTS.md](../../../AGENTS.md) still governs. These are the parts that matter most here.

**Starting**

- Fetch first. Make your branch from `origin/integrate/story-to-build`, then merge `origin/main` into it. The integration branch has the game; main has these prompts and the latest story. (Prompt 1 works on `integrate/story-to-build` itself, and merges main into it.)
- If the idea ledger conflicts in that merge, keep every row and use main's next unused ID.
- Push your own branch. Don't merge it into anything. Paul decides after reading your report. (Prompt 8 has one exception, for art.)
- Other prompts may be running. Leave the inbox, the ledger, the order of operations, status, roadmap and story files alone, and list what should change in your receipt under "Tracking updates."

**Limits**

- No fail state, no punishing timers, and nothing that has to be read.
- No family likeness, photos or voices in anything playable. Nobody is hurt, and weapons only ever strike the gold.
- Never record the kids' voices or faces, and never upload or commit anything about them. Play notes stay on the family's computer.
- No purchases, new outside services, deployments or force-pushes. One Unity Editor at a time.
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
