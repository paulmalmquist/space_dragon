# The cloud does the work, not the laptop

December 24, 2026 · SD-152 · [Inbox](../../ideas/INBOX.md#december-24-2026--the-cloud-instead-of-the-laptop-sd-152) · [The night shift](../plans/ASSET_NIGHT_SHIFT.md) · [What ran](../reports/2026-12-24-asset-workshop/README.md)

> Can we get something working through railway
>
> Or another cloud computing service so we don’t need desktop plugged in

## What Paul decided (CONFIRMED)

- The work shouldn't depend on his laptop being on and plugged in.
- A cloud service can do it. Railway was his first idea, and another one is fine.

## Where each part runs

| Part | Where | Cost | Today |
| --- | --- | --- | --- |
| Make a new model and judge it | An AI's own cloud computer | Part of the AI's plan | Works. Astra made and judged [five](https://github.com/paulmalmquist/space_dragon/blob/art/night-shift/docs/reports/2026-12-24-night-shift/README.md) this way. |
| Rebuild it, check it and photograph it | GitHub's computers: the [asset workshop](../../tools/asset-workshop/README.md) | [Free](https://docs.github.com/en/actions/reference/runners/github-hosted-runners) for a public repository | Works. |
| Put it in the game, test it and build it | Unity's own build service | [Free](https://discussions.unity.com/t/is-mac-build-100-free-minutes-for-unity-build-after-q1-of-2026-every-month-or-only-once/1696004) for 200 Windows and 100 Linux minutes a month | Needs a one-time setup by Paul, then [prompt 9](../plans/astra/9-unity-in-the-cloud.md) |
| Check the speed | The Lenovo, whenever somebody opens the web version on it | Nothing | After the step above |

## Why not Railway for this

- It has [no graphics cards](https://docs.railway.com/platform/compare-to-northflank), so it can't run an AI 3D generator either.
- Blender used 1.2 GB of memory to build the sofa. Railway's [free plan](https://docs.railway.com/reference/pricing/plans) gives half a gigabyte, and the next one starts at $5 a month. GitHub's machine for this repository has four processor cores and 16 GB, costs nothing, and needs no new account.
- Unity's free license doesn't stretch to a machine like that. See below.

Railway would suit something else: a link where the family plays the web version, or online saves if the game ever wants them.

## Why Unity needs its own service

The laptop runs Unity Personal, the free license. As we read [Unity's terms](https://unity.com/legal/editor-terms-of-service/software), Personal can't be used on a build server, and running the Editor on a cloud machine is allowed only in narrow cases. People who tried it anyway [report](https://github.com/brezzy1337/GameCI-Workflows/pull/4) that the license won't activate there. So GitHub, Railway and Astra's cloud computer are out. Unity's own build service works with the free license.

## What changes

- The night shift no longer needs the Lenovo left on. That replaces "What it needs from Paul" and the laptop steps in the first version of [the plan](../plans/ASSET_NIGHT_SHIFT.md).
- [Prompt 8](../plans/astra/8-asset-night-shift.md)'s second part moves to [prompt 9](../plans/astra/9-unity-in-the-cloud.md).
- GitHub's checks keep a copy of the big models between runs. They were downloading all of them six times for every push.

## What doesn't change

- [The protected list](2026-12-24-assets-without-review.md#what-it-doesnt-change), and everything else that's Paul's: money, new accounts, `main`, releases and publishing.
- No account was opened, nothing was bought and no game was deployed. The workshop's page is pictures of ordinary objects, in a repository that's already public.
- Unity on the Lenovo still works as before. Controllers, sound and real speed can only be checked there.

## Open

- **Paul's setup of Unity's build service.**
- **Who works nights.** Astra can work in the cloud with the laptop off, but a scheduled task that works on a project's files [needs the computer on](https://learn.chatgpt.com/docs/automations.md). Either Paul starts Astra when he wants a batch, or a Claude scheduled task takes the night, since those run in the cloud. OpenAI is also rolling out an always-on agent it calls a dot, on some plans.
- **Where a play link would live,** and who can open it.
