# 8. The asset night shift

**Part one is done.** Astra pushed it to `art/night-shift` on December 24. **Part two no longer needs the Lenovo** ([SD-152](../../decisions/2026-12-24-cloud-not-laptop.md)): [prompt 9](9-unity-in-the-cloud.md) puts the models in the game first, and part two below follows it, in the cloud. Where this page says Lenovo or Windows player, read the web version of the game, except for real speed. Branch: `art/night-shift`. The [shared rules](README.md#rules-every-prompt-shares) apply, with one exception, in part two.

## The goal

The game's 3D assets get more realistic every night without Paul. The workflow finds what looks least real, makes a better one, puts it in, and takes it back out if it isn't better. [The plan](../ASSET_NIGHT_SHIFT.md) has the whole design.

## Read first

- [The plan](../ASSET_NIGHT_SHIFT.md) and [what Paul did and didn't hand over](../../decisions/2026-12-24-assets-without-review.md). The protected list is absolute.
- [The sofa trial](../../reports/2026-12-24-sofa-trial/README.md), with its two scripts. The picture is the bar: at least that good.
- [The asset pipeline](../../ASSET_PIPELINE.md) and `tools/unity/prepare-*.mjs`, for how models already arrive with checks and license records.
- `Runtime/ContactHome.cs`, which draws the opening's furniture in code, plus `tools/phase0/` and `tools/unity/run-town-journey.ps1`, which already film the game, time its frames and take 17 fixed views.

## Part one: build it, switched off

- **The slot list and its loader.** Each changeable thing has a name, a version in use and a version 0, which is today's look, code-drawn furniture included. A missing or broken model falls back to version 0. With every slot at version 0, every scene is unchanged.
- **The finishing script and the fact checks,** for all three routes in the plan. Leave the AI-generator route as an empty socket. Don't open accounts, spend money or send anything to a generator.
- **The judge and its exam.** Build the exam from Paul's dated choices in the repo, plus planted flaws. The judge decides nothing until it passes.
- **The first room.** Candidates for the opening's sofa, TV and console, desk and computer, and shelves and books, plus one traffic car. For each: the model, its lighter versions, its license card, and before-and-after pictures.

## Part two: put it to work

- Use the slots, pictures and minute budget from [prompt 9](9-unity-in-the-cloud.md). Set each scene's limits from what the Lenovo really does, the first time somebody opens the web version there.
- Run one full night in the cloud while you watch. Then it runs every night, started by whoever [Paul picks](../../decisions/2026-12-24-cloud-not-laptop.md#open). It skips the night if Unity's free minutes are nearly used up or another run is still going. **Since December 27, a night shift starts no Unity cloud build.** It photographs with the workshop and an existing player, and puts new models on the [waiting list](../quality-loop.md#waiting-for-next-cloud-build) for the next milestone build ([cloud build budget](../quality-loop.md#cloud-build-budget)).
- **The exception to the shared rules:** changes that contain only new asset files, the slot list and the log, and that pass every check, merge themselves into `build/together`. Anything else waits for Paul. Nothing goes to `main`.
- Keep one before-and-after sheet up to date at `docs/reports/night-shift/latest.jpg`, readable on a phone, with a plain line under each pair.

## Prove it can say no

This matters more than a good first night. Feed it each of these, and show that it's rejected for the right reason and the old version is still there:

- a realistic Victorian sofa for the living room;
- the trial's first try, with the repeating wrinkles;
- a beautiful model with 480,000 triangles;
- a model with no license record;
- a model that's 20% too big;
- a file that won't open;
- a change to something on the protected list;
- a good model that makes the scene too slow.

Then show that "undo the sofa" and the off switch both work.

## Done looks like

- **Part one:** one command takes a job from brief to verdict with nobody helping. The judge has passed its exam, the first room's candidates are ready, and every planted failure that doesn't need Unity was caught.
- **Part two:** three nights in a row have run unattended. Every kept change is in the game, every rejected one is out, and the game is no slower than the limit.
- Paul's message has the before-and-after sheet and how to undo something. Nothing in it asks him to approve anything.
