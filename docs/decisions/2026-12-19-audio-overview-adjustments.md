# Decision: adjustments after the audio overview

**Date:** December 19, 2026 (America/New_York)  
**Tracking:** SD-127 to SD-132  
**Decided by:** the owner, in the Space Dragon chat, after listening to an audio overview of the story documents, then answering four follow-up questions.  
**Scope:** story documentation only. Nothing playable, no Unity project, no asset and no build changes with this record.

## What the owner said

Verbatim, in one message:

> Ok I just listened to the audio overview and have some adjustments
>
> Everyone’s suit flies so some of the lessons learned need to change
>
> No neighbor stowaway.
>
> Start with finding the scared animal and have it sense the language and method of communication
>
> Morrow keeps himself alive by becoming a machine and believes the best way forward for any world is to become this way. Interchangeable parts.
>
> Stress more loss of critical thinking rather than convenience. Get that word out of the overview.
>
> Dig a bit deeper than we currently are. I love a lot of it but feel the meat of the operations need some refinement.
>
> Take some deeper digs at more serious villains and insidious machine behavior and acolytes of the machine god

The owner's answers to the follow-up questions:

| Question | Answer |
| --- | --- |
| Where should the story start with finding the scared animal? | **The first Earth mission.** The Passenger moves to chapter 2. |
| How big a part of play is the animal's sensing? | "Let the suits translate and the animal explain hand wave initially" |
| When do the suits start flying? | **The first night.** The suit reveal ends with the family's first flight. |
| Without the stowaway, who takes the neighbor's later role? | **A traveling acolyte.** A helpful local joins the crew on the Market Moon, is secretly one of Morrow's acolytes, takes the Bridge at the Forge, and turns back in Act III. |

## Decisions

| ID | Decision | Authority |
| --- | --- | --- |
| **SD-127** | **Every suit flies, from the first night.** Lessons that relied on someone not being able to get up or across are rewritten. | CONFIRMED: flight and its timing. PROPOSED: each suit's flight style, the rewritten lessons, and alley-oops recast as boosts. |
| **SD-128** | **No neighbor stowaway.** The neighbor stays on Earth. Her Act II–III role (taking Morrow's offer, taking the Bridge, turning back in the Rest Garden) passes to a traveling acolyte. | CONFIRMED: no stowaway, and a traveling acolyte takes the role. PROPOSED: the acolyte's name (Ferro), who she is and how she turns. |
| **SD-129** | **The story starts with finding the scared animal**, on the first Earth mission. It senses the SOS's language and its method of communication. That is the first explanation for why the family understands; **the suits translate** from then on. | CONFIRMED. The scene is PROPOSED. |
| **SD-130** | **Morrow keeps himself alive by becoming a machine,** and believes every world should become one too. **Interchangeable parts.** | CONFIRMED. How he did it, and what's left of him, are PROPOSED. |
| **SD-131** | **The theme is the loss of critical thinking.** The earlier treatment's word for the takeover is removed from the story documents. | CONFIRMED. The new wording is PROPOSED. |
| **SD-132** | **Go deeper.** Refine the meat of each mission, and take deeper digs at serious villains, insidious machine behavior and the machine god's acolytes. | CONFIRMED direction. All the content is PROPOSED. |

## What changes

- **The theme.** Morrow's pitch is still comfort (SD-118). What it costs is thinking: machines that check, choose, decide and do for you, until a world stops asking why and can be replaced one part at a time. See [the machine and its acolytes](../story/THE_MACHINE_AND_ITS_ACOLYTES.md) and the revised [treatment](../story/MACHINE_GOD_AND_ELEMENTAL_SUITS.md).
- **Morrow.** A held note can't last forever. To keep holding, he replaced each part of himself that wore out with a gold one that couldn't, until almost nothing of the dragon was left. His gospel is interchangeable parts: if every part can be swapped, nothing ever has to end, and nobody is ever missed.
- **His acolytes.** There's now a hierarchy:
  - **Rook**, his herald;
  - **a Keeper on each world,** the person who said the first yes and now speaks for the Keep;
  - **Ferro**, the traveling acolyte;
  - **the Fitted**, people who chose gold parts that think for them;
  - his machines.
- **The missions.** Each world's Keep was built from five yeses, and its five missions undo them in reverse. Every mission has a "find out" step, in which the family looks, compares, asks and works it out for themselves.
- **Act I order.** The Passenger is the first mission. The other Act I missions keep their order after it.
- **The neighbor.** She stays on Earth to keep an eye on things. That's where the secret act already finds her.

## Superseded guidance

| Earlier guidance | Now |
| --- | --- |
| The treatment's statement: "a machine that does everything for you keeps you small" | The new statement is about thinking: *a machine that answers every question teaches you to stop asking.* |
| Treatment guardrail: "he holds worlds still and never converts anyone into a machine" | He **invites** worlds to become machines. People who accept choose each part themselves, one at a time. Nothing is forced, there is no hive mind, nobody is hurt, and anyone can take a part off by making a choice of their own. Held worlds stay held, unharmed. |
| [Language](../story/LANGUAGE_AND_TRANSLATION.md): the suits are the whole hand-wave, said once at Lantern Rock | The suits still translate (SD-069 stands). The passenger is the first explanation, in chapter 2, when it hears the SOS and the family understands it for the first time. The Lantern Rock line remains, with one addition. |
| The stowaway in [A2-00](../story/archive/scripts/A2-00_THE_CROSSING.md), [Act II](../story/archive/ACT_II_ANSWER_THE_CALL.md) §4, the [Acts II & III overview](../story/archive/ACTS_II_III_THE_ROAD_TO_VIERA.md), [Act III](../story/archive/ACT_III_THE_ROAD_TO_VIERA.md) and the [villain arc](../story/VILLAIN_ARC.md) | No stowaway. The Temptation's third offer, the Bridge taken at the Forge, the figure held at Morrow's side and the one who returns the Bridge are now Ferro (PROPOSED). This later owner direction supersedes the neighbor's fall and return as approved with the villain arc on October 30. |
| [Suit reveals](../story/SUIT_REVEALS_AND_STARTING_ABILITIES.md): Thruster Hop; Dad's flight thrusters with timing OPEN (SD-091) | Every suit flies from the first night, each in its own style. The Tunnel Run (SD-091) is unaffected as a cinematic idea. |
| [Combat](../gameplay/COMBAT_SYSTEM.md): an alley-oop launches a family member "into the air" from the ground | Alley-oops stay (owner direction, October 29). A launch now flings a flying partner faster and harder than any suit flies on its own. This is PROPOSED, and the on-foot traversal and arena builds are unaffected until a production decision schedules flight. |
| Storybook Act I order: Space Blocks, Rooftop Stars, Heavy Haul, The Passenger | The Passenger, Space Blocks, Rooftop Stars, Heavy Haul, then the rest as before |

## Production boundaries

- **Flight in the on-foot builds** (Luke's Playground, Luke's Arena) is a real production consequence. It is recorded here as OPEN and not scheduled. No code, scene or test changed.
- **VR.** A flying third-person camera is a comfort question for the bookmarked [VR readiness](../engineering/VR_READINESS.md) work. Nothing is added now.
- **Learning rules hold.** The new theme about thinking for yourself never turns help into failure. The Core's help asks with you; it never shames a child for using it, and assisted answers advance the story the same way ([learning rules](../learning/LEARNING_RULES.md)).
- **Safety rules hold.** Every machine powers down, nobody is hurt, there is no fail state, and people, including acolytes, are never fought.
