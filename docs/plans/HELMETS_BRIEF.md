# Helmets brief

**SD-163** · December 27, 2026 · [Decision](../decisions/2026-12-27-party-block-supplies-helmets-boarding.md) · Master list [G13](MASTER_LIST.md#g13--helmets)

## Paul's words (CONFIRMED)

> Put helmets on everyone (more daft punk than power ranger looking)

## What that asks for

Read as a feel, not a copy. The feel is **sleek and calm**: one smooth shell, one dark glossy visor that wraps round the face, almost no surface detail, and the colour doing the talking. The thing to stay away from is **costume-hero busy**: sculpted mouth plates, fins, crests, diamond visors and stickers.

| Keep | Avoid |
| --- | --- |
| One-piece rounded shell, a little egg-shaped, narrowing slightly at the jaw | Separate mouth plate, sculpted cheeks or brow ridges |
| A dark, mirror-smooth visor band that wraps most of the way round | Shaped eye holes, a diamond or T visor, lenses |
| Gloss clear-coat shell, the suit's own colour | Logos, numbers, letters or emblems (nothing to read) |
| One quiet detail per member, in light or metal | Fins, antennae, crests, spikes |
| The same family of shape for all five | Five unrelated helmets |

Every shape, visor cut and colour scheme is original. Nothing is traced, modelled or named after any real act, show or toy.

## Per member (colours from canon; details PROPOSED)

| Member | Shell | One detail | Source |
| --- | --- | --- | --- |
| Paul | Gloss black | A thin red glowing line above the visor | Black with red glowing trim, always (SD-092) |
| Maria | Purple | A violet-white glowing collar ring | Purple, confirmed; violet-white seams proposed |
| Luke | Red, with a blue jaw | A gold collar ring | Red, blue and gold is the v0.1 candidate, not locked |
| Luna | Pink | Two small rounded side pods | Pink, confirmed |
| Lyla | Neutral pearl, **provisional** | A pale scanner line across the brow | Her suit colour is OPEN |

## Story rules that still hold

- The helmet folds up from the collar in under a second, and back down ([suit reveals](../story/SUIT_REVEALS_AND_STARTING_ABILITIES.md)). It is **down in story scenes so faces show**, and up for flight, hazards and combat. Paul's line sets the up look for all five and replaces the five different up looks in the suit reveals (two of which showed the face through the visor).
- Children's helmets are the same shape scaled down to their heads, never an adult silhouette.
- No family likeness anywhere: the candidates are photographed empty, on the floor.

## How candidates are made and judged

1. **Source:** [helmets.py](../../assets/source/helmets/v1/helmets.py), built from nothing in Blender 4.3.2. No scans, downloads or generators.
2. **Workshop:** push to `art/helmets`. [The helmet workshop](../../.github/workflows/helmet-workshop.yml) builds the five models, four views each and a line-up on GitHub's machines, free for this public repository, and keeps them as a run artifact for 14 days. Nothing is committed back.
3. **Screenshot judge:** [gate.py](../../tools/helmets/gate.py) scores every view with the [screenshot judge](../../tools/screenshot_judge/README.md). Lighting at least 45 and shadow contact at least 40 on every view, and under 12,000 triangles per helmet *(proposed floors)*. Texture is reported, not gated: the judge rewards fine detail, and a smooth gloss shell is meant to be plain.
4. **Paul:** passing the judge is not approval. Helmets are part of the suits, on the [protected list](../decisions/2026-12-24-assets-without-review.md#what-it-doesnt-change). Show Paul the line-up; he says which switch on.
5. **Lenovo:** only after that, fit them to the suits' neck rings with the fold-up animation ([prompt 16](astra/16-boarding-and-party-guard.md), part C).

## Results

Kept in the master list's change log and [the quality loop](quality-loop.md#log), with the workshop run linked.
