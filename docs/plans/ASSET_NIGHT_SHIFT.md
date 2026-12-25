# The asset night shift

**For:** Paul, then Astra. **Written:** December 24, 2026, against `main@3930351` and `integrate/story-to-build@d51f877`.
**Tracking:** SD-151 ([inbox](../../ideas/INBOX.md#december-24-2026--better-3d-assets-without-paul-sd-151), [decision](../decisions/2026-12-24-assets-without-review.md)) and SD-152 ([it runs in the cloud](../decisions/2026-12-24-cloud-not-laptop.md)).
**Status:** Paul's request is CONFIRMED. The design is PROPOSED. Astra has built the cloud half and [five new models](https://github.com/paulmalmquist/space_dragon/blob/art/night-shift/docs/reports/2026-12-24-night-shift/README.md) on `art/night-shift`, and Claude has added [three more](https://github.com/paulmalmquist/space_dragon/blob/art/night-shift/docs/reports/2026-12-24-night-shift-two/README.md). GitHub's computers [rebuild and photograph them](../reports/2026-12-24-asset-workshop/README.md), and the [family's website](https://space-dragon-production.up.railway.app/models/) shows each one beside today's. None of it is in the game yet.

**Owner request (verbatim, December 24, 2026):**

> Design a workflow to generate better more realistic 3D assets without my involvement and inject them into the game

## The idea

Every night, computers in the cloud take the same pictures of the game and find the thing that looks least real. They make a better one, put it in, and take the pictures again. If the new one doesn't look better, or it's too heavy, the old one goes back by itself. The laptop can be off.

Paul approves nothing. There's a [before-and-after page](https://space-dragon-production.up.railway.app/models/) if he wants to look, and "undo the sofa" is enough to undo the sofa.

![The living-room sofa today, above a realistic version made by script](../reports/2026-12-24-sofa-trial/before-after.jpg)

*The trial. Top: the sofa in the game today. Bottom: made by a script in about four minutes, for free. Both rendered in Blender.*

## What the trial settled

- **Flat surfaces are the biggest problem.** The opening's furniture is painted in solid colors, and the traffic SUV and the enemy drone have no texture maps at all.
- **Real doesn't have to mean heavy.** The new sofa has 6,848 triangles. That matters, because the Lenovo has built-in graphics and about 14 GB of memory.
- **"Is it the right thing?" comes before "is it prettier?"** The free sofas were realistic, and Victorian.
- **The judge has to say why.** The first try passed every measurement and still looked wrong. One clear sentence fixed it.

## One night, step by step

1. **Look.** Take the same fixed pictures in the web version of the game, every time.
2. **Pick.** A judge names what looks least real in each picture. Things that are bigger on screen and seen more often count for more. The top one that isn't protected is tonight's job. Light and materials can be the job too, not only objects.
3. **Brief.** Half a page: what it is, its real-world size, what it's made of, how close the camera gets, what can't change, and its limits.
4. **Make.** Up to three candidates, by the routes below.
5. **Finish.** A script fixes the scale and the pivot, moves fine detail into textures, and makes lighter versions for farther away.
6. **Check the facts.** Right size. Within its triangle and texture limits. No holes or loose pieces. License on file. Opens in Unity. Nothing about collisions or movement changed. Whatever the game adds to it still works, such as roof racks and brake lights. One failure, and it's out.
7. **Judge the look.** See [the judge](#the-judge). A loser goes back with the reason. After three tries, that job is parked and the next one starts.
8. **Swap it in.** See [how a new thing gets in](#how-a-new-thing-gets-into-the-game).
9. **Prove it.** Take the pictures again, run the tests, and add up the scene's weight. Keep it only if the whole picture looks better, every test passes, and the scene is inside its limit. Otherwise the old one goes back. The real speed gets measured the next time somebody opens the game on the Lenovo, and anything that made it too slow goes back then.
10. **Write it down.** What changed, why, where it came from, its license, what it cost, and the two pictures. Only winners go in the repo. Rejected tries stay with the cloud run for two weeks, and then they're gone.

**It finishes one place before starting the next.** One realistic sofa in a room of flat boxes looks worse than either. The opening living room comes first.

## Three ways to make a thing

| Route | Best for | Cost |
| --- | --- | --- |
| **1. Find** a scanned one | Plants, everyday objects, materials, skies | Free. Poly Haven's scans are CC0, and the game already uses some. |
| **2. Build** the shape by script and dress it in scanned materials | Furniture, buildings, cars, machines: anything whose shape is known | Free. This is the trial's route, and the main one. |
| **3. Generate** it with AI from a picture | Creatures, gold machines, odd props nobody has scanned | Off until Paul allows a budget. See below. |

**About AI generators.** They're the obvious first idea, and they belong third:

- The best open one, TRELLIS.2, needs an NVIDIA card with at least 24 GB of memory, so it can't run on the Lenovo.
- Raw results need real cleanup. In one [December test](https://voyager.so/blog/free-ai-3d-model-generator), a toy robot came back as 105 separate pieces and 484,000 triangles.
- They cost little. [Tripo](https://developers.tripo3d.ai/en/pricing) charges $0.30 to $0.40 for a textured model from an image. Renting a [24 GB card at Hugging Face](https://huggingface.co/docs/hub/jobs-pricing) runs $1.00 to $1.50 an hour, billed by the minute from a prepaid balance. Whichever is used has to be prepaid, so the balance is the limit.
- They never make people, and they never see a private photo.

If Paul says yes later, the first job is a bake-off: ten objects, every generator, same checks, same judge. The winner becomes route 3.

## The judge

The judge stands in for Paul's eye, so it gets the strictest rules.

- **The maker never judges.** Two fresh AI sessions do, and they aren't told which picture is new.
- **They always see the same views:** the object alone in plain light, and the whole picture from the game.
- **Three questions, in order.** Is it the right thing? Does it look real? Does it belong with what's around it?
- **Every question is asked twice, with the pictures swapped.** In [a June study](https://arxiv.org/html/2606.18451) of this kind of judging, about a quarter of the verdicts flipped when the pictures traded places. An answer that flips doesn't count.
- **A tie keeps the old one.**
- **It passes an exam first.** That study never checked its judges against people. So before this judge decides anything, it takes a test built from choices Paul has already made, such as the dragon he picked over the earlier ones, plus pairs with planted flaws: a blurred texture, a wrong size, a missing leg, two identical pictures. It has to get at least nine out of ten. It retakes the exam whenever the AI model changes.

## How a new thing gets into the game

Today every scene names its model files directly, or draws the furniture in code, so changing a sofa means changing code. The fix is a **slot list**: one file that gives every changeable thing a name, such as `home.sofa`, and says which version is in use.

- A scene asks for `home.sofa`. It never asks for a file.
- Swapping is one line in the list. Undoing is the same line, changed back.
- Version 0 is always what's there today, including furniture drawn in code. If a new model is missing or broken, version 0 shows up. There's never a hole.
- Only what you see changes. The old object keeps doing the work: collisions, buttons, where you can walk.

## How Paul stays out of it, and stays in charge

- **What it can never touch** is in [the decision](../decisions/2026-12-24-assets-without-review.md#what-it-doesnt-change): the family, the dragon, the shape of the house and street, anything kids read or learn from, and anything Paul has already chosen. If he says he doesn't like something, it goes to the top of the job list instead.
- **Art-only changes merge themselves** into `build/together` ([SD-154](../decisions/2026-12-25-one-shared-build.md)). They never go to `main` or a release.
- **Undo** works by name, at any time.
- **Off** is one line in the slot list.
- **It only speaks up** if it's stuck three nights in a row, hasn't been able to run for a week, or needs something that's Paul's to decide.

## What it needs from Paul, once

1. [Setting up Unity's build service](astra/9-unity-in-the-cloud.md#pauls-setup-once). Without it, new models can only get into the game on the Lenovo.
2. A yes or no to [running every night by itself](../decisions/2026-12-24-cloud-not-laptop.md#open).
3. If he ever wants AI-made creatures: a small prepaid budget.

## Limits to start with

These are starting points. The first measurements on the Lenovo replace them.

| | Limit |
| --- | --- |
| Most objects | 10,000 triangles up close, 1K textures |
| Things the camera gets close to | 25,000 triangles, 2K textures |
| Frame time | Under 33 ms for 95% of frames, and no more than 1 ms slower than the night before |
| Each scene | A total for memory and frame time, so small costs can't pile up unnoticed |
| Jobs per night | One, until ten nights in a row have gone well |

## Order of work

1. **Done, December 24:** the slot list, the finishing script, the fact checks, the judge and its exam, and the first eight models, all switched off. The [asset workshop](../../tools/asset-workshop/README.md) rebuilds and photographs them on GitHub.
2. **Next, once Paul has set up Unity's build service:** [prompt 9](astra/9-unity-in-the-cloud.md) builds the web version in the cloud, connects the slots and takes the first pictures of the real game.
3. **Then every night,** in the cloud. If a night is skipped, nothing breaks.

**Made so far:** the opening room's sofa, TV and console, desk and computer, and shelves and books, then all three traffic cars and the Dogfight's enemy.

**Likely next,** though the pictures decide: the poles, mailboxes and bins along the street, and a lighter shade tree. The rescue pod gets new surfaces only. Its shape and moving parts stay. Paul picked the family minivan himself, so it's left alone.

## What could go wrong

| Risk | What stops it |
| --- | --- |
| Prettier, but wrong | "Is it the right thing?" comes first, and so does the brief |
| Objects that don't match each other | One room at a time, one shared set of materials, and a judge who sees the whole picture |
| A model that looks right and doesn't fit the game | A check at every spot where the game attaches something |
| A judge that's easily fooled | The exam, two judges, swapped pictures, and ties keep the old one |
| A game that gets slower bit by bit | A limit for each scene as well as each object |
| Something you can't walk past anymore | Collisions and sizes never change, and the tests run every night |
| An asset we don't have the right to use | No license record, no entry |
| Surprise spending | Nothing paid without Paul's yes, and then prepaid only |

## Sources

- [The trial](../reports/2026-12-24-sofa-trial/README.md), and the game's own files at the commits above.
- Poly Haven's [license](https://polyhaven.com/license) and [API terms](https://github.com/Poly-Haven/Public-API/blob/master/ToS.md).
- TRELLIS.2's [requirements and license](https://github.com/microsoft/TRELLIS.2).
- Codex [scheduled tasks](https://learn.chatgpt.com/docs/automations?surface=codex). Where each part runs, and why, is in [the cloud decision](../decisions/2026-12-24-cloud-not-laptop.md).
- Linked where they're used: the generator test, the prices and the study of AI judges.
