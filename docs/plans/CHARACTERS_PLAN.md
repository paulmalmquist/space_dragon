# Characters: what we have, what's missing, and how to make them

**Written:** December 28, 2026, for Paul's request (SD-176): "Take a look at the game and the characters and make a checklist. Make a recommendation on how best to create our characters in the game. Full body front side back left right pics etc and how best to accomplish this."

**Status:** PROPOSED plan. Nothing here switches a character on, approves a likeness or spends money. The phone shot list is in [CHARACTER_PHOTO_SHOT_LIST.md](CHARACTER_PHOTO_SHOT_LIST.md). Turnaround sheets of today's characters are in [the evidence report](../reports/2026-12-28-character-turnarounds/README.md).

## One person across scenes · December 29

**December 29 · [CADENCE](../reports/2026-12-29-cadence/README.md)** keeps the same five identities and packed expressions. The common layer fits longer hair, sets eye colour and governs blinks. Station timing, task gaze and the extra motion at the ends of the hair run only in Evenfall. Keep the original 56 joints for saved motion and clothing. Repeat the close views after changing either rig or wardrobe.

**CONFIRMED** by Paul. Each family member has one identity across the Unity game. New performances start with the same character and movement. A scene can add a meaningful action, such as operating a yoke, making a spoken sound, sitting in a van or catching a tether. Seats, relative heights and animation clip names never determine who someone is.

**IMPLEMENTED on `lenovo/shared-cast`**. [FamilyMember](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Family/FamilyMember.cs) owns each ID, gait, suit colors, proportions for portrait shading and individual rhythm. [FamilyMotion](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Family/FamilyMotion.cs) is shared. [FamilyFigure](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Family/FamilyFigure.cs) resolves the fitted Tripo actor. Personal photos were not used. Lyla’s colors are still provisional.

Change a person in the common source and run the [cast checks](../../tools/story/README.md). Keep the chapter’s view, seated controls, recorded acting and traversal targets in their respective scenes. See the [verification report](../reports/2026-12-29-floorplan/unison.md) for the exact scope and outstanding checks.

[ENSEMBLE](../reports/2026-12-29-floorplan/ensemble.md) uses the chapter's recorded gait clips in the van sequence and for Arena partners. Launch, shield, seat and bag gestures depend on the task. Luke keeps the traversal controller’s foot planting, climb, swing and reach on his shared figure. Arena and boarding use the same helmet reader. The Windows review leaves the integrated export and live device checks open.

[LIFELIKE](../reports/2026-12-29-floorplan/lifelike.md) brings the fitted suits, family motion, First Contact and the corrected lawn into the Windows review. The original inventory below is historical. The current Unity cast uses Tripo figures and the shared adult actors in Arena.

### Luke at five and a half · December 29 follow-up

**CONFIRMED feedback**, SD-176 and PG-05. Luke reads too old and the wall climb and blue web look mechanical. The shared cast and traversal writer owns the follow-up. The precise treatments below are **PROPOSED**.

- Compare the same Luke in First Contact, The Hum, Playground, the school route and Evenfall. Check the base face and proportions in `tools/tripo/cabin-crew.py` and `FamilyFigure`. In `PersonAvatar.LukePose`, the legacy eye line enlarges Luke. Keep his own stature and retarget camera height, reach and stride separately.
- In `HeroSimulation.TryClimb/StepClimb` retain the wall plane and ledge. Have `PersonAvatar.Present` plant each hand and foot, load the supporting leg, lift the pelvis, then clear the lip. Judge the side view at normal speed and look for sliding contacts at half speed.
- Share the cast, slack, tension, release and recoil between `PlaygroundGame.Present` and `ArenaGame.Present`. Preserve the physical anchor and wrist. Check the blue line at launch, peak load and release. Review the yard suit catch independently because the story uses support legs there.
- The Arena boost currently spans the distance between Paul’s hands and Luke’s boots with two energy trails. Check physical distance and timing before describing it as a hand catch. Compare LIFELIKE’s Arena launch at 4.9 s, climb at 10.8 s and swing at 13.4 s with the revised performance.

## Paul's pick, December 28

Paul chose Tripo: "Use my Tripo to do the characters". The first set is made: [five figures](../reports/2026-12-28-tripo-family/README.md) from written descriptions, realistic, rigged, at the family's heights, about 60,000 triangles each, all off. They have no face shapes yet, so they can't talk or blink, and they aren't likenesses because no photo went in. [Lenovo prompt 24](astra/24-tripo-family-figures.md) verified all five Humanoid imports in a separate Windows player. The [film, views and live frame times](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-28-tripo-family/README.md) compare them with the Story cast. Maria needed Enforce T-Pose. None needed manual bone mapping. The ten-figure scene measured 3.68 ms at p95 against 1.68 ms for the current five. The comparison below is kept as written.

**Then, December 28, 2:30 PM ET, Paul:** "Yes, use our photos". The family's photos may go into his Tripo account to make likeness figures. He sends them in the channel, following the [shot list](CHARACTER_PHOTO_SHOT_LIST.md), his own first. Raw photos stay out of the public repo (on the Lenovo in `private-capture/`, which Git ignores); the Tripo models made from them may go in. Each likeness figure is judged against the written-description figure of the same person and stays off until Paul has seen it.

## The short answer (written before Paul's pick)

1. **The family's faces and bodies:** build all five people in **Character Creator 5 with Headshot 3** (Reallusion, Windows, runs on the Lenovo), from photos Paul takes on his phone. It is the only route that gives us, in one tool: a face that looks like the person, clean animation-ready topology, 52 facial shapes plus mouth shapes for speech, real hair, a Humanoid rig Unity already understands, child bodies, and an age slider for the grown-up kids and older parents in the finale. It costs money (about $330 for CC5 and $130 to $199 for Headshot 3 as of April 2026), so it waits for Paul's yes.
2. **Suits and helmets:** keep making them ourselves, as now. The suit generator ([`tools/story/suit.py`](../../tools/story/suit.py)) and the helmet workshop already make original designs. They get re-grown on the new bodies.
3. **Tripo:** use it for what it is good at: Morrow's gold machine body, the dragon's organic look, props, enemies and the crowd. Not for the family's faces.
4. **Pilot Paul first,** not a child. He is an adult who can approve his own likeness, the photos are his to take, and a grown-up face shows quickly whether the route reaches "GTA V level". Then Maria, then the kids.
5. **No-cost fallback** if Paul says no to buying: stay on the Rocketbox people, give each a distinct face and real hair from free MIT stock, and use Tripo for body-shape studies. It will not reach likeness.

## What the game has today

Measured from the files on `build/together` (commit 9b0229c). Every person in the game is built from the free [Microsoft Rocketbox](https://github.com/microsoft/Microsoft-Rocketbox) library (MIT), reshaped and re-dressed by [`tools/story`](../../tools/story/README.md). None is a likeness of anyone in the family ([NOTICE](../../unity/SpaceDragon/StoryData/NOTICE.md)).

| Figure | Where it is used | Source | Height | Body + head triangles | Suit triangles |
| --- | --- | --- | --- | --- | --- |
| Paul | Chapter one (The Hum), boarding | Rocketbox `Male_Adult_02` | 1.81 m | 6,608 | 68,824 |
| Maria | Chapter one, Town Drive driver | Rocketbox `Female_Adult_08` | 1.71 m | 7,506 | 49,721 |
| Luke | Chapter one | Rocketbox `Male_Child_01`, head grown 13% | 1.24 m | 6,660 | 48,226 |
| Luna | Chapter one | Rocketbox `Female_Child_01`, shrunk, head grown 40% | 0.90 m | 7,102 | 37,041 |
| Lyla | Chapter one | **Luna's body and Luna's face**, a different pajama colour | 0.90 m | (shared) | 37,128 |
| Playground hero | Luke's Playground, Arena, Relay Run | Rocketbox child, a generic stand-in on purpose ([provenance](../../unity/SpaceDragon/Assets/SpaceDragon/Playground/Imported/Characters/PROVENANCE.json)) | 1.43 m | not measured here | none |
| Pedestrians | Town Drive | `adult-female.glb`, `adult-male.glb` | | not measured here | none |
| Boarding member | Dogfight | Chapter one's suit files, placeholder helmet (TETHER) | | | as the suits |
| Helmets | Workshop only, off | [`art/helmets`](https://github.com/paulmalmquist/space_dragon/tree/art/helmets), five built, 8,456 to 9,128 triangles, 20 of 20 views pass the judge | | | |
| Morrow | Nowhere yet | | | | |
| The dragon | Dogfight, Launch | Oscar Creativo dragon (CC BY 4.0) with this project's armor; organic look not built | | | |

What that means for the look:

- **The people are low-detail stock figures.** A person's body and head are about 7,000 triangles with 2K textures. A GTA V hero is several times that, with separate eyes, teeth, eyelashes and hair. The suits (37,000 to 69,000 triangles) are already in that range; the people under them aren't.
- **Nobody looks like the family yet.** Maria's and Paul's faces are stock faces; the twins share one stock face.
- **Hair is a solid painted shell.** [`avatar.py`](../../tools/story/avatar.py) drops Rocketbox's see-through strand layer (`"drop": ["opacity"]`), so hair reads as a helmet of colour up close.
- **Faces can already talk.** Each person keeps 14 mouth shapes, blinks, brows, smile and frown from Rocketbox, and the story uses them. Any new route must give at least these.
- **Motion is shared and good enough to keep.** 66 Rocketbox clips (idles, talk, listen, sit, walk, run, cheer, wave) in `motion.sda`, plus the walking and hand fixes measured in the [master list](MASTER_LIST.md) (HUM-04, HUM-14). A Humanoid rig keeps all of it.
- **One outfit each.** Pajamas and a sweater for the living-room night. Town Drive, school pick-up and the errands need day clothes.
- **Sizes need checking.** The twins are 0.90 m tall in the game. Paul's photos with a measured height settle every figure's size.

## The checklist, per character

`✓` done · `~` partial or placeholder · `✗` missing · `—` not needed. "Likeness" needs Paul's say (SD-125 allows it; how it is made is a separate decision).

| Item | Paul | Maria | Luke | Luna | Lyla | Grown Luke, Luna, Lyla | Older Paul, Maria | Morrow | Dragon |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Own body at real height | ~ stock | ~ stock | ~ stock | ~ stock, size unchecked | ✗ shares Luna's | ✗ | ✗ | ✗ | ✓ machine; size spec drafted (DR-01) |
| Own face (likeness) | ✗ | ✗ | ✗ | ✗ | ✗ shares Luna's | ✗ | ✗ | ✗ light, then gold | — |
| Eyes, teeth, lashes as real parts | ~ Rocketbox | ~ | ~ | ~ | ~ | ✗ | ✗ | — | ~ |
| Real hair (strand cards) | ✗ solid shell | ✗ solid shell | ✗ solid shell | ✗ solid shell | ✗ solid shell | ✗ | ✗ | — | — |
| Everyday clothes (night) | ✓ sweater | ✓ tee and jeans | ✓ pajamas | ✓ pajamas | ✓ pajamas | ✗ | ✗ | — | — |
| Day clothes (Town Drive, school, errands) | ✗ | ✗ | ✗ | ✗ | ✗ | — | — | — | — |
| Suit | ✓ black, red light | ✓ purple | ✓ blue, gold | ✓ pink | ~ colour OPEN | ✗ adult suits | ✗ | — | ✓ armor |
| Helmet | ~ built, off | ~ built, off | ~ built, off | ~ built, off | ~ built, off | ✗ | ✗ | — | — |
| Helmet folds up and down (HEL-04) | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | — | — |
| Body rig | ✓ 56 bones | ✓ | ✓ | ✓ | ✓ shared | ✗ | ✗ | ✗ | ✓ |
| Speech shapes and blinks | ✓ 14 + blinks | ✓ | ✓ | ✓ | ✓ shared | ✗ | ✗ | ✗ | — |
| Full expressions (52 shapes) | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | — |
| Walk, run, idle, talk clips | ✓ | ✓ | ✓ | ✓ | ✓ | reuse | reuse | ✗ flight | ✓ flight |
| Power poses and suit-up moments (HUM-06) | ~ not judged | ~ | ~ | ~ | ~ scan | ✗ | ✗ | ✗ | — |
| Near and far detail levels | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ~ |
| Passes the screenshot judge in a turnaround | ✗ not run | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ~ |
| Paul's look review | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✓ chosen |

Also on the list: the Luke's Playground stand-in (generic on purpose until Luke's own figure exists, PG-05), Luke's sidekick placeholder, the boarding member (should become whoever is boarding, in their own suit and helmet), the town's people (Tripo or stock, never a real neighbour) and Ferro, Morrow's herald and the Keepers once their chapters arrive.

## The ways to make them, compared

| Route | Looks like the family? | Ready to animate? | Children? | Grown-ups and older parents? | Cost | Effort | Verdict |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Character Creator 5 + Headshot 3** | Yes. Headshot 3 builds a rigged head from one face photo and fits the body to full-body photos | Yes. Clean topology, facial shapes, mouth shapes, Humanoid rig, LOD tools; exports FBX to Unity, Blender and Unreal | Yes, CC has child bodies and morphs | Yes, from the same head with age morphs, so a grown Luke still looks like Luke | About $330 + $130 to $199, one-time, Windows | Medium: about a day per person once set up, plus our import | **Recommended for the five people** |
| MetaHuman (Epic) | Best faces available (Mesh to MetaHuman from a phone scan) | In Unreal. Since June 2025 MetaHumans may be used in Unity, free under $1M revenue, but the face rig, strand hair and outfits don't come across as they are; each needs converting | Poorly: adult bodies only, children need workarounds | Yes | Free | High: Unreal on the Lenovo, a conversion pipeline we would have to build and maintain | Not worth it for Unity and kids |
| Tripo image or multiview to model | Roughly, from a distance. Faces come out soft and waxy | Partly: auto-rig gives a body skeleton, no facial shapes, one merged mesh with baked light | Yes, as a shape | Only as separate generations, so they drift from each other | On Paul's plan | Low per try, high to fix | **Use for Morrow, the dragon's organic look, props, crowd and enemies** |
| Phone scan (Polycam, RealityScan) | Yes for the head, if the person sits still | No: a scan needs cleaning and re-building before it moves | Hard: kids move during a scan | No | Free tiers | Medium | Optional extra input for Headshot (it can wrap a scanned head) |
| Keep Rocketbox and improve it | No | Yes, as now | Yes | Weakly | Free | Low | **The fallback** if Paul doesn't buy CC |
| Commission an artist | Yes, the best possible | Yes | Yes | Yes | Roughly $1,000 to $5,000 per person, ten people | Low for us, slow | Too costly for ten figures; possible later for one hero face |
| Our own Blender modelling from photos | Slowly, if at all | Yes, with work | Yes | Yes | Free | Very high | No, except suits and helmets, which we already do |

Prices are from Reallusion's April 2026 launch notes ([Digital Production](https://digitalproduction.com/2026/04/28/reallusion-ships-headshot-3-for-cc5/), [Reallusion pricing](https://www.reallusion.com/plan-and-pricing/individual/perpetual?product=cc)) and the MetaHuman licence change ([CG Channel](https://www.cgchannel.com/2025/06/you-can-now-sell-metahumans-or-use-them-in-unity-or-godot/)). Check the current price and whether the free trial can export before buying.

## The recommended pipeline, step by step

1. **Paul decides** (see the end): buy CC5 and Headshot 3 or not; whether the family photos may go into Headshot (it runs on the Lenovo; its optional AI clean-up may use Reallusion's online credits); where the raw photos live.
2. **Capture** with the [phone shot list](CHARACTER_PHOTO_SHOT_LIST.md): about 25 photos and two short videos per person, plus a measured height. Paul first.
3. **Head:** Headshot 3 from the front face photo, checked against the side and 3/4 photos. Neutral expression, mouth closed, hair kept separate.
4. **Body:** fit the CC body to the full-body photos and the measured height. Kids keep child proportions (no shrunk adults, as the [Blender handoff](../BLENDER_CHARACTER_HANDOFF.md) says).
5. **Hair, eyes, teeth:** CC hair cards close to each person's real cut; eye colour from the eye close-up.
6. **Clothes:** the night outfits first (chapter one), then one day outfit each for Town Drive and the school run.
7. **Grown and older versions** (finale, FIN-02): duplicate each head and age it with CC's morphs. Paul and Maria review these together, since nobody can photograph a grown-up twin.
8. **Review sheet:** render each figure as a turnaround on a 1 m grid in neutral light: front, 3/4, left, back, right, plus face front, 3/4 and side, like the [current sheets](../reports/2026-12-28-character-turnarounds/README.md). Run the screenshot judge. Paul looks at the face separately from the suit.
9. **Into the game:** export FBX and feed it to [`avatar.py`](../../tools/story/avatar.py), which already turns a Rocketbox FBX into the story's format. It needs a bone-name map (CC's names to Rocketbox's), a facial-shape map (CC's shapes to the 14 mouth shapes and the expressions the story uses), and to keep hair cards instead of dropping them. Unity's Humanoid rig keeps the 66 clips and the walk and hand fixes. Proposed budget for a close-up hero: about 40,000 to 60,000 triangles with clothes and hair, with two lower detail levels for the chase and crowd views *(proposed; measure on the Lenovo)*.
10. **Suits and helmets:** re-run `suit.py` on each new body so the suits fit, then fit the chosen helmets (HEL-04).
11. **Check in the player:** a Windows film of The Hum with the new Paul beside the old, the walk meter and the frame-time check (DF-01 style) before switching anyone on.

Only one person at a time until the pilot passes. One writer owns the CC project on the Lenovo.

## What Paul decides

- **Buy CC5 and Headshot 3?** About $460 to $530 one-time. Without it, the fallback is improved stock figures, not the family.
- **May the family's photos go into Headshot?** SD-125 allows likeness but keeps "how it's made, external generators" separate. Paul's own photos first; the kids' after he's seen his.
- **Where the raw photos live.** Recommended: on the Lenovo only, in a folder Git ignores, not in the public repo. The finished in-game figures will be public with the repo either way.
- **Are Luna and Lyla identical twins?** If not, each needs her own face (today they share one).
- **Lyla's suit colour** is still OPEN; it can wait until her figure is built.
- **Helmets:** pick from the five built (master list row 36), still waiting.
