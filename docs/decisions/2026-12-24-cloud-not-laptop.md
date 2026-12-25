# The cloud does the work, not the laptop

December 24, 2026 · SD-152 · [Inbox](../../ideas/INBOX.md#december-24-2026--the-cloud-instead-of-the-laptop-sd-152) · [The night shift](../plans/ASSET_NIGHT_SHIFT.md) · [What ran](../reports/2026-12-24-asset-workshop/README.md) · [The website](../reports/2026-12-24-family-site/README.md)

> Can we get something working through railway
>
> Or another cloud computing service so we don’t need desktop plugged in

Later that day, when the workshop was running on GitHub and Railway had been suggested for a link where the family can play:

> Use Railway for this

## What Paul decided (CONFIRMED)

- The work shouldn't depend on his laptop being on and plugged in.
- A cloud service can do it. Railway was his first idea, and another one is fine.
- Use Railway. We took that to mean the family's link, because the free computers already do the heavy work.

## Where each part runs

| Part | Where | Cost | Today |
| --- | --- | --- | --- |
| Make a new model and judge it | An AI's own cloud computer | Part of the AI's plan | Works. Astra made and judged [five](https://github.com/paulmalmquist/space_dragon/blob/art/night-shift/docs/reports/2026-12-24-night-shift/README.md) this way, and Claude [three](https://github.com/paulmalmquist/space_dragon/blob/art/night-shift/docs/reports/2026-12-24-night-shift-two/README.md). |
| Rebuild it, check it and photograph it | GitHub's computers: the [asset workshop](../../tools/asset-workshop/README.md) | [Free](https://docs.github.com/en/actions/reference/runners/github-hosted-runners) for a public repository | Works. |
| Put it in the game, test it and build it | Unity's own build service | [Free](https://discussions.unity.com/t/is-mac-build-100-free-minutes-for-unity-build-after-q1-of-2026-every-month-or-only-once/1696004) for 200 Windows and 100 Linux minutes a month | Needs a one-time setup by Paul, then [prompt 9](../plans/astra/9-unity-in-the-cloud.md) |
| Play the first toy, and see each new model beside today's | Railway: the [family's website](../../tools/family-site/README.md) | A few cents a month | [Live](https://space-dragon-production.up.railway.app). |
| Check the speed | The Lenovo, whenever somebody opens the web version on it | Nothing | After the step above |

## What Railway does, and what it doesn't

It hosts the family's website: one small service that sleeps when nobody's using it. It doesn't rebuild the models, for three reasons.

- **Money.** GitHub's computers do that for free, with four processor cores and 16 GB of memory. Railway would charge for every run, toward a monthly spending limit that Paul's other projects share.
- **Graphics.** It has [no graphics cards](https://docs.railway.com/platform/compare-to-northflank), so it can't run an AI 3D generator either.
- **Unity.** The free license doesn't stretch to a machine like that. See below.

Online saves could live on Railway later, if the game ever wants them.

## Why Unity needs its own service

The laptop runs Unity Personal, the free license. As we read [Unity's terms](https://unity.com/legal/editor-terms-of-service/software), Personal can't be used on a build server, and running the Editor on a cloud machine is allowed only in narrow cases. People who tried it anyway [report](https://github.com/brezzy1337/GameCI-Workflows/pull/4) that the license won't activate there. So GitHub, Railway and Astra's cloud computer are out. Unity's own build service works with the free license.

## What changes

- The night shift no longer needs the Lenovo left on. That replaces "What it needs from Paul" and the laptop steps in the first version of [the plan](../plans/ASSET_NIGHT_SHIFT.md).
- [Prompt 8](../plans/astra/8-asset-night-shift.md)'s second part moves to [prompt 9](../plans/astra/9-unity-in-the-cloud.md).
- The family has a link to open on any phone, tablet or computer. New models show up on it by themselves. Games are added on purpose.
- GitHub's checks keep a copy of the big models between runs. They were downloading all of them six times for every push.

## What doesn't change

- [The protected list](2026-12-24-assets-without-review.md#what-it-doesnt-change), and everything else that's Paul's: money, new accounts, `main`, releases and publishing.
- No new account was opened and nothing was bought. The game itself isn't on the website, and neither are photos, voices or notes about the kids.
- Unity on the Lenovo still works as before. Controllers, sound and real speed can only be checked there.

## Open

- **Paul's setup of Unity's build service.**
- **Whether it runs every night by itself.** On December 24, Claude offered to take the night shift. Paul said, "Just continue work now," so it made a batch that evening, and nothing is scheduled. A Claude scheduled task could take every night, since those run in the cloud. Astra can work in the cloud with the laptop off, but its scheduled tasks on a project's files [need the computer on](https://learn.chatgpt.com/docs/automations.md). OpenAI is also rolling out an always-on agent it calls a dot, on some plans. Railway can run an AI on a schedule too, billed by use.
- **Whether the game goes on the website too,** once Unity's web version builds in the cloud. Anyone with the link can open what's on it.
