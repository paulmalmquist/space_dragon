# Script — The Hum, Day 1, revised: the boom, Dad goes alone, and why home isn't safe

**Status:** PROPOSED draft (SD-189), waiting for Paul's read. Nothing here is voiced or built yet. When he keeps it, it replaces the matching parts of [A1-00 First Contact](A1-00_FIRST_CONTACT.md) and [chapter 1](../storybook/CH01_THE_HUM.md), and the build's scenes 1 to 10 ([The Hum](../../engineering/THE_HUM.md)) change to match.
**Why:** [decision](../../decisions/2026-12-29-the-hum-why-home-is-unsafe.md). **Paul's words (CONFIRMED),** December 29, 9:17 AM ET:

> The initial hum day 1 scene needs to change. Upon hitting the backyard ground. It needs to shake and make a loud boom noise. Dad tells the rest of the family (who is more in shock) to stay calm and he'll go see what happened.
> He tells the family to stay back and he investigates himself. Pick up from there and fill in the more plausible reaction that arrives at the family gaining their suits and receiving the SOS, accepting the challenge. I would think staying home being too dangerous is better so think through that. Staying home too dangerous and excusing the scavenger hunt is the problem that needs solving. Go

**Where it happens (SD-190, [the house layout](../../plans/HOUSE_LAYOUT.md)):** the family starts in the **kids playroom** by the yard. The stream plays on the playroom's wall TV from Dad's laptop on the console under it, so "the computer" in the lines below is that laptop and its picture is on the TV. Past the playroom is the **kitchen** with its island, then the **dining room** open to the **theater room**, with the stairs behind the theater sofa and the front of the house beyond. The glass door to the yard is in the playroom.

Tags as in [A1-00](A1-00_FIRST_CONTACT.md#conventions): **[CINE]**, **[PLAY]**, **[HINT 1/2/3]**, **[SFX]**, **[STATE]**. Every line is a placeholder for the voice workshop. Nothing has to be read, nothing can be lost, and every wait finishes by itself (V4).

## Why home isn't safe, in one breath

The Core hums to call its scattered pieces home, and every piece hums back, so each one still out in town is a line pointing at the family's back yard; the gold scouts follow that hum and turn whatever they touch to still gold, and the Core can't be hushed for long because humming is how it breathes. So the only way the house gets safe is to bring every piece home first, before the scouts or the van with the dish find them.

## The beats

| # | Beat | What's new | Build scene it changes |
| --- | --- | --- | --- |
| 1 | The countdown and the signal | Unchanged up to "It's off." | 1 |
| 2 | **The boom** | The landing is a loud boom and the house shakes. The family is frozen in shock | 1 (end) |
| 3 | **Dad: stay calm, stay back** | Paul goes alone with the flashlight. Everyone else watches from the glass door | 1 to 2 |
| 4 | **Dad alone in the yard** | No fire. He shuts off the burst sprinkler. Three close looks, with the family's voices from the door | 2 |
| 5 | **Someone's calling it in** | A neighbor's voice over the fence, on the phone | 2 |
| 6 | The fence and Dad's suit | The family breaks "stay back" because Dad cries out | 3 |
| 7 | Maria, Luke, Luna, Lyla | Same reveals, same order | 4 to 7 |
| 8 | Five Together and the map | Unchanged | 7 |
| 9 | **The call** | The Core plays its SOS. Through the suits, one word comes through: "Help." The Core says its first words | 7 (end) |
| 10 | First flight | Same, until Lyla spots gold over town and scans one. A scout turns toward the house | 8 |
| 11 | **The scout** | Maria's shield over everyone, Luna's goo hushes the Core, the scout turns the sprinkler and Luna's bucket to gold and passes | New, between 8 and 9 |
| 12 | **The kitchen island** | The map, the van rolling past, why every other plan fails, and the yes | 9 |
| 13 | Goodnight | Maria keeps the Core's hum low. Paul watches the sky. "First light." | 10 |

---

## 1 · The countdown and the signal

Unchanged from [A1-00a and A1-00b](A1-00_FIRST_CONTACT.md#a1-00a--launch-night-sd-m1) up to:

> MARIA: "...Did you turn it off?"
>
> PAUL: "It's off."

## 2 · The boom

**[CINE]** The back window goes white-blue as the streak crosses it, and a rushing sound grows overhead for about a second. Then nothing for half a beat.

**[SFX] [CAMERA]** **BOOM.** The house shakes for about a second and a half: the window buzzes in its frame, the lamp swings, a row of toys rattles off its shelf, a picture frame drops off the shelf, the lights dip and come back. Lyla's tower falls (unchanged). Then, outside, a car alarm a few houses away, a dog barking, and under it a hiss. The full cue and the shake are in the [sound list](../../plans/SOUND_LIST.md#the-hum-revised-landing-proposed-sd-189).

**[CINE]** Nobody moves. Luna has her face in Maria's shirt. Lyla holds a block in each hand and doesn't put either down. Luke is the first one up, at the glass.

> LUKE: "Something's in the backyard!"
>
> PAUL: "Luke. Away from the glass."
>
> MARIA (quietly): "Paul, what was that?"

## 3 · Dad: stay calm, stay back

Paul is the calm one, the way a parent is when the kids are watching his face.

> PAUL: "Okay. Is everybody okay?" *(a nod from each)* "Okay. Everybody stay calm. I'm going to go see what happened."
>
> LUKE: "I want to see!"
>
> PAUL: "Not this time, bud. Stay back from the door."
>
> MARIA: "Paul—"
>
> PAUL: "If I yell, you take the kids out the front. Okay?"
>
> LUNA (muffled): "Daddy, don't."
>
> PAUL: "I'll be right there, where you can see me."

He takes the flashlight out of the kitchen drawer and slides the back door open.

**[PLAY]** One press: Dad steps out (replaces "Go see, together!"). **[HINT 2]** PAUL: "Stay there. I'll be right back." **[HINT 3]** He goes by himself.

**[STATE]** `a1_backyard_reached = true` → **[SAVE cp_a1_01_backyard]** (same checkpoint, new staging).

**Why a kid believes it:** a loud boom could mean fire or something sharp, so a grown-up checks first, and he says where he'll be.

## 4 · Dad alone in the yard

**[CINE]** The porch light makes a yellow circle on the grass. Past it, there's a dent in the lawn about as wide as a kiddie pool, grass thrown out in a ring, steam rising. The sprinkler line has burst into a little fountain. A whole section of the back fence is lying flat over something that glows.

The camera stays with Paul, and every so often cuts back to four faces at the glass door.

Paul checks the things a dad checks, out loud, partly for them.

> PAUL: "No fire." *(he sweeps the flashlight)* "Nothing's burning."

He walks to the side of the house and turns the sprinkler valve. The fountain sinks to a dribble. The puddle stays.

**[PLAY]** Hold to turn the valve *(PROPOSED, optional; it finishes by itself after a few seconds)*.

> PAUL: "Okay. That's the water."

Then he goes closer. The three looks from [A1-01b](A1-00_FIRST_CONTACT.md#a1-01b--up-close-proposed-sd-165) stay, with the same lines, but Paul is alone at the pod and the family calls from the doorway. Two lines change speaker, because only Paul is close enough to feel it.

| Look | What Paul sees | Lines |
| --- | --- | --- |
| 1 | His flashlight finds the symbol glowing in the seam | LUKE (from the door): "Dad! It's the shape from the computer!" / PAUL: "Same shape. Same as the screen." / LYLA (from the door): "Why?" |
| 2 | He crouches, hand out, not touching. The glow breathes, then stutters | PAUL: "It's warm. I can feel it from here." *(was Maria's)* / LUNA (whisper, from the door): "It's sleeping." / MARIA (from the door): "Paul, I think it's hurt." |
| 3 | Under the dribble, the pod is humming | LUKE: "Is it from the rocket?" / PAUL: "No, bud. That's not from any rocket." / PAUL: "It's humming, like the computer did." / MARIA: "It sounds like it's asking for something." |
| Close | Paul looks up at the sky, then back | LUKE: "Who sent it?" / PAUL: "Somebody a long way from here. I don't think it was looking for us. We were just the closest." |

Maria's "Well. We're here now." moves to beat 6, when she's beside him.

## 5 · Someone's calling it in

**[SFX]** Over the fence, two houses down, a porch light comes on, and a neighbor's voice carries, muffled, on the phone. The neighbor is never seen.

> NEIGHBOR (off): "...right behind the houses on our street. A fireball, I'm telling you. Yes. I'll stay on the line."

Paul looks toward the voice, then down at the glow under the fence panel. It stutters again.

> PAUL (to himself): "Okay. Let's get this off you."

**Why it's here:** the call is how the van with the dish knows to come (the [parts race](../../decisions/2026-12-28-the-parts-race.md) has the government follow phone calls and people pointing at the sky).

## 6 · The fence, Dad's suit, and "so much for staying back"

**[PLAY]** Hold: Paul lifts the fence panel (unchanged control). The ribbon of light climbs his arms and covers him in black plates edged with red, and the panel is suddenly as light as cardboard.

> PAUL: "Whoa— whoa!"

That's the one sound that undoes "stay back". Maria is out the door before she decides to be, Luna on her hip, and Luke is past both of them.

> MARIA: "PAUL!"
>
> PAUL: "I'm okay! I'm okay. It's—" *(he looks at his arms)* "Okay. That's new."
>
> LUKE: "DAD. You're IRON—"
>
> PAUL: "Let's not say it yet."
>
> MARIA (beside him now, looking at the pod, at the yard, at all of them): "Well. We're here now."
>
> PAUL (looking at the whole family in the yard): "So much for staying back."

**Why a kid believes it:** Mom runs to Dad when he yells, and kids follow Mom. Lyla comes last, by herself, the way a three-year-old does.

## 7 · Maria, Luke, Luna, Lyla

Unchanged in order, triggers and lines: the pod hisses and Maria shields Luna; Luke climbs the playset to watch more streaks split toward town, slips and is caught ("One went by my school!"); Luna stomps the sprinkler puddle that's still there and wakes the pod ("It's singing."); Lyla asks why until her visor drops. See [A1-02](A1-00_FIRST_CONTACT.md#a1-02--five-suits-full-in-the-suit-doc-production-cues-here).

## 8 · Five Together and the map

Unchanged: [A1-02f](A1-00_FIRST_CONTACT.md#a1-02f--five-together-sd-m1-playable). Lyla's scan steadies the picture, the first archive card, then the town map with the glows. LUKE: "That's… our town."

## 9 · The call

**[CINE]** The map folds back, and the Core shows one more thing, the picture that broke up on the computer: a sky the wrong colour, far away. This time it holds still long enough to see gold creeping across that sky like frost across a window. A voice is singing under it, the same almost-tune, breaking up.

**[SFX]** The five suits hum along with it. And inside the song, for one moment, everybody understands a word. The suits carry it, the way they'll later carry every language the family meets (the [language rule](../LANGUAGE_AND_TRANSLATION.md)).

> VOICE IN THE SONG (through the suits, one word): "...help..."

The picture breaks up.

> PAUL: "That's not a picture of a dragon. It's a message."
>
> MARIA: "Somebody's asking for help."
>
> LUKE: "Who?"
>
> LYLA: "Why?"

**[CINE]** The Core's seams pulse. Then it speaks for the first time, flat and careful, in a voice made of bits of the family's own words, like a parrot that has only just started:

> CORE: "Help."
>
> CORE *(the map flickers up again, the glows pulsing)*: "Pieces."

> LUKE: "It talks!"
>
> PAUL: "It's copying us."

**[STATE]** `sos_heard_first = true` (new, PROPOSED), `core_words = ["help", "pieces"]` (new). `sos_notes_restored` stays 0: this is the call's first word, not one of its notes.

**What the family knows now:** someone far away is calling for help, this thing carried the call, and it wants its pieces back. They still don't know who, where, or about another universe (that's chapter 2 and [The Answer](A1-07_THE_ANSWER.md)).

## 10 · First flight, and gold over town

Unchanged until the top of the flight: the boots light, everyone goes up their own way, five in a line holding hands over the street.

> LUKE: "Higher."
>
> PAUL: "Not tonight, bud."

**[CINE]** Lyla points across town.

> LYLA: "Ooh. Sparkly."

Far off, low over the rooftops, a line of dull gold glints is sweeping across the town in rows, the way a lawnmower goes across a lawn, toward one of the glows. **[PLAY] Lyla's scan** (one press at the glint; **[HINT 3]** everyone points and the scan happens). *Ding.* A new card in her visor: a small gold flying machine, with a dish on its front that ripples when the hum reaches it.

> LYLA: "It's *listening*!"

One scout breaks out of the line and turns, slowly, toward their street.

> CORE (from the yard below, in Paul's own words): "Stay back."
>
> PAUL: "Everybody down. Now. Quiet."

**Why a kid believes it:** Lyla's scan is how they know the gold things hunt by sound; she shows it, nobody has to explain it (P12: Lyla "reveals information about enemies and areas").

**[STATE]** `archive_card_scout = true` (new).

## 11 · The scout

**[CINE]** They come down fast in the middle of the yard, next to the Core. Its hum is the loudest thing on the street.

> ★ MARIA: "Everybody stay together."

**[PLAY]** Hold: Maria's shield closes into a dome over all five of them and the Core (her party block, [SD-161](../../decisions/2026-12-27-party-block-supplies-helmets-boarding.md)). Holding isn't required: let go and it holds by itself.

The scout comes over the roofline, slow, its gold catching the porch light. It hangs over the yard. Its dish turns toward the hum.

> PAUL (whisper): "It can hear it."

Luna has an idea, the way three-year-olds do, without asking.

**[PLAY]** One press: **Luna's Shh.** She splats a big handful of pink goo right on top of the Core. **[HINT 2]** LUNA: "Shhh!" **[HINT 3]** She does it on her own.

> LUNA: "Shhhhh."

**[SFX]** The hum goes thick and muffled, then almost nothing.

The scout drifts lower. Its light slides over the dome and off it. Where the light touches the sprinkler head, the dribble of water stops in the air and turns to gold, a little frozen fountain. Luna's sand bucket in the grass goes gold and shiny and still. Nothing under the dome is touched.

Then the scout's dish turns away, toward a hum somewhere across town, and it slides off over the rooftops.

**[CINE]** Under the goo, the Core's glow sinks. It flickers. It's struggling.

> MARIA: "It can't breathe under there."

She peels the goo away and lays her hand on the Core. A soft purple glow (her Soothe) and the hum comes back, low and slow, like a baby rocked back to sleep.

> CORE (very quiet): "Stay... together."
>
> LUNA (holding up her bucket): "My bucket's *gold*."
>
> LYLA (tapping the gold sprinkler): "Why?"
>
> PAUL: "I don't know. But nothing that thing touched is moving any more."

**It can't be lost (V4):** the scout always passes. There's nothing to fail, only three presses that each finish by themselves.

**[STATE]** `a1_scout_passed = true` (new) → **[SAVE cp_a1_02b_scout]** (new, PROPOSED).

## 12 · The kitchen island

**[CINE]** Inside, lights low, blinds down. The Core on its blanket by the playroom's back door, a ribbon of its light running to Dad's laptop, and the playroom TV a planning station showing the town map with pictures for words. Maria keeps one hand on the Core. The family stands round the kitchen island next door, where they can see the TV through the wide opening.

The ★ lines stay first:

> LUKE: "There's one by my school!"
>
> ★ MARIA: "And that one's somewhere we already go."
>
> ★ PAUL: "Looks like we've got a different kind of shopping list."

Now the map shows more than it did in the yard: tiny gold sparks moving over the town in rows, from glow to glow.

**[SFX]** Out front, an engine, slow. Headlights slide across the ceiling. Through the theater room's tall front window, past the dining table: a plain white van with a dish on its roof, rolling down the street at walking speed, something inside beeping. It reaches the corner, waits, and turns away. Nobody breathes until it's gone.

> LUKE (whisper): "Who's *that*?"
>
> MARIA: "Somebody called about the boom. They're looking for it."

Then the family does what families do: they try every easier answer first, and each one fails for a reason a kid can say back.

> PAUL: "We could give it to them."
>
> MARIA (looking at the Core under her hand): "And they put it in a box in a building somewhere. It's hurt, Paul."
>
> LUKE: "And they can't even see the gold ones."
>
> PAUL: "Then we put it in the van and drive it away. Tonight."

**[CINE]** The Core hums, and on the map every glow pulses back at it. A thin line of light runs from each glow across town to one spot: their house.

> LYLA (pointing at the lines): "Why?"
>
> PAUL (slowly): "It's calling its pieces. And they're calling back." *(he follows a line with his finger)* "Every one of those points right at us."
>
> MARIA: "So wherever we take it, they lead the gold ones straight to it."
>
> LUKE: "And if the gold ones get the pieces first…"

Luna holds up her gold bucket.

> MARIA: "Then we keep it quiet. Luna's goo—"
>
> LUNA: "It got sad."
>
> MARIA: "It can't breathe under it. We can hush it a little. Not for long."
>
> CORE: "Pieces… return. Calling… stops."

Paul and Maria look at each other.

> PAUL: "So this house is only safe…"
>
> MARIA: "…once every piece is home."
>
> LUKE: "Before the gold ones."
>
> LYLA: "And the *van*!"

**The plan, said once, in pictures on the map** (the Day 2 race's rules, [RACE-03](../../plans/MASTER_LIST.md#g17--the-parts-race)):

> PAUL *(a glow on the map)*: "Lyla finds them." *(Lyla's visor shimmers)* "Luna hushes them." *(Luna holds up gooey hands)* "And Mama keeps everybody safe."
>
> LUKE: "Do we all go?"
>
> MARIA: "You're not staying anywhere those gold things can find you. You stay next to me, inside my shield."
>
> PAUL: "And somebody has to stay with this one." *(the Core)* "That's me. Luke, you're my lookout."
>
> LUKE: "On the *roof*?"
>
> PAUL: "…On the roof. With all four arms holding on."
>
> MARIA: "First light. Before anybody else is up."

**The yes.** Paul looks at the Core, then at the four of them.

> PAUL: "Somebody sent this a very long way to get help. It landed in our yard. Nobody picked us."
>
> MARIA: "But we're here."
>
> PAUL: "So we help."

**[PLAY]** One press: **hands in.** Five hands in the middle of the kitchen island, five suits glowing their five colours. **[HINT 3]** They put them in together.

> FAMILY: "Together."
>
> LUNA (the preschool's glow pulsing brightest, because it's closest): "MINE!"

**[STATE]** `challenge_accepted = true` (new), `map_revealed = true`, `mission_race_available = true` (new; the race replaces `mission_preschool_available` as Day 2's first step, as the [race decision](../../decisions/2026-12-28-the-parts-race.md) already set) → **[SAVE cp_a1_03_map]**.

**What this yes is, and isn't:** it's a yes to bring the Core's pieces home and help whoever is calling. The bigger yes, to fly the finished dragon to another universe, stays where Act I puts it, at the end of [The Answer](A1-07_THE_ANSWER.md), once they know what they're answering ("We weren't chosen. We were in range. Then we chose to help."). Tonight is the first, smaller "we help".

## 13 · Goodnight

**[CINE]** Bedtime happens anyway. Paul carries Lyla, asleep mid-"why". Luke's suit folds into a cuff around his wrist. On the way past the back door, Luna stops.

> LUNA (whisper): "Night-night."

The Core hums back at her, softer (unchanged).

Then, new: Maria doesn't go up. She sits on the floor by the back door with her hand on the Core, a faint purple glow keeping its hum low. Paul stands at the back window with the lights off, watching the sky. Far off, a single dull gold glint crosses under the clouds and goes on.

> PAUL (quietly): "First light."
>
> MARIA: "First light."

Under the Core's soft hum, lower than anything, the one steady note that doesn't belong to the Core goes on (unchanged; the [twist](../MACHINE_GOD_AND_ELEMENTAL_SUITS.md#the-twist-earth-was-on-the-list)). Nobody hears it.

**Next:** Day 2, [the parts race](../../decisions/2026-12-28-the-parts-race.md), at first light.

---

## Every reason, the way a kid would say it

| Question a kid might ask | The answer the scene shows |
| --- | --- |
| Why does Dad go alone? | A loud boom could be a fire. Grown-ups check first, and he said where he'd be. |
| Why does everybody come out anyway? | Dad yelled. Mom ran to him, and the kids followed Mom. |
| How do they know the gold things hunt by sound? | Lyla scanned one. Her card shows its dish listening. |
| Why isn't home safe? | The Core hums to call its pieces, the pieces hum back, and the gold things follow the hum. Every piece out there points at the house. |
| Why not just hide it? | Goo makes it quiet, but it can't breathe under goo. |
| Why not give it to the van people? | They'd put a hurt thing in a box, and they can't even see the gold ones. |
| Why not drive it far away? | The pieces would still call it, so the gold things would follow them to it. |
| What happens if the gold things get there first? | Whatever they touch turns to still gold, like the sprinkler and Luna's bucket. |
| Why wear the suits? | Mama's shield hid everyone, the gold never touched them, Lyla's scan finds pieces and Luna's goo hushes them. |
| Why do the kids go? | The safest place is inside Mama's shield, and only Lyla can find them and only Luna can hush them. |
| Why tomorrow morning? | The van comes back in daylight, and the gold things keep looking all night. |

## What it adds to the build, for later

Not to be built until Paul has read this (owner gate: no new story on a scene before he's seen it; the code waits). Then:

- **Length:** about 90 to 120 seconds more than today's 342.73 s Windows run (HUM-01's seven-minute limit would need to rise to about nine).
- **New beats:** the boom and shake, Dad's solo walk (one press and the optional valve), the neighbor's voice, the call and the Core's first words, Lyla's scout card, the scout under the dome (three presses), the van at the window, hands in.
- **New lines:** about 65 new or moved, besides the 13 close-look lines that stay (two change speaker), all for the voice workshop's stock voices, plus one neighbor voice and the Core's voice (stage 1, [SD-179](../../decisions/2026-12-28-the-dragon-family-size-and-freedom.md#his-voice-cold-then-warm-sd-179)).
- **New models:** a gold scout (one of the five Tripo enemy craft may fit; unjudged), the gold sprinkler and bucket, the white van with a dish (the Tripo white minivan or Town Drive's van with a dish added).
- **New state and saves:** `sos_heard_first`, `core_words`, `archive_card_scout`, `a1_scout_passed`, `challenge_accepted`, `mission_race_available`; one new checkpoint, `cp_a1_02b_scout`. Each applied once and safe to replay, as today.
