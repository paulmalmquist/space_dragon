# Script — The Hum, Day 1, revised: a normal evening, an emergency, and why home isn't safe

**Status:** PROPOSED draft (SD-189, with beats 1 to 12 rewritten January 1 for SD-202), waiting for Paul's read. Nothing here is voiced or built yet. When he keeps it, it replaces the matching parts of [A1-00 First Contact](A1-00_FIRST_CONTACT.md), and the build's scenes 1 to 10 ([The Hum](../../engineering/THE_HUM.md)) change to match. Beats 1 to 12 are [chapter 1](../storybook/CH01_THE_HUM.md) as far as the map. Beats 13 to 17 aren't in the chapter yet.
**Why:** the [January 1 decision](../../decisions/2027-01-01-a-normal-day-and-an-emergency.md) and the [December 29 decision](../../decisions/2026-12-29-the-hum-why-home-is-unsafe.md). **Paul's words (CONFIRMED),** January 1:

> We're going to have dad walk down the stairs after a moment coding on the computer to take somewhat of a mental snapshot of his family in the living room/tv room, do something innocuous (maybe a short tutorial command like open the fridge) and then the sos arrives. It should read more like an emergency rather than a cute curiosity. He investigates first , then Luke might escape into see if out of curiosity and Maria runs out to protect which triggers her suit. We would just need to trigger the girls suits. This can breathe to give to player an opportunity to acquaint

> Rocket launch part can go away. I think the mental portrait of a normal day is what I'm after

And December 29, which still stands:

> Upon hitting the backyard ground. It needs to shake and make a loud boom noise. Dad tells the rest of the family (who is more in shock) to stay calm and he'll go see what happened. He tells the family to stay back and he investigates himself. [...] Staying home too dangerous and excusing the scavenger hunt is the problem that needs solving.

**Where it happens (SD-190, [the house layout](../../plans/HOUSE_LAYOUT.md#who-can-see-what-january-1)):** Dad starts upstairs, at the desk in the corner of the bedroom. The stairs come down by the **theater room** and the **dining room**, both dark. He goes through the **kitchen**, and around its corner is the **kids' playroom**, where the family is on the sofa. They face the small TV and the glass door to the yard. From the fridge Dad can see neither one (Paul, January 1).

Tags as in [A1-00](A1-00_FIRST_CONTACT.md#conventions): **[CINE]**, **[PLAY]**, **[HINT 1/2/3]**, **[SFX]**, **[STATE]**. Every line is a placeholder for the voice workshop. Nothing has to be read, nothing can be lost, and every wait finishes by itself (V4).

## Why home isn't safe, in one breath

The Core hums to call its scattered pieces home, and every piece hums back, so each one still out in town is a line pointing at the family's back yard; the gold scouts follow that hum and turn whatever they touch to still gold, and the Core can't be hushed for long because humming is how it breathes. So the only way the house gets safe is to bring every piece home first, before the scouts or the van with the dish find them.

## The beats

| # | Beat | You are | Build scene it changes |
| --- | --- | --- | --- |
| 1 | The desk | Dad | Replaces 1, the countdown |
| 2 | **The stairs, and the picture he takes** | Dad | New |
| 3 | The playroom and the fridge | Dad | New |
| 4 | **The call** | Dad | 1 (the signal) |
| 5 | The boom, and around the corner | Dad | 1 (end) to 2 |
| 6 | Dad in the yard, and inside the helmet. **His suit** | Dad, then Dad in first person | 2 and 3 |
| 7 | Luke goes to the top. **His suit** | Luke | 5 |
| 8 | Maria gets in between. **Her suit** | Maria | 4 |
| 9 | Luna gets in front of Mama. **Her suit** | Luna | 6 |
| 10 | Lyla stands still. **Her suit**, and "*We* do it" | Lyla, then everybody | 7 |
| 11 | The wet grass | Anybody | New |
| 12 | The half-dragon and the map | Lyla's scan | 7 |
| 13 | **The message** | | 7 (end) |
| 14 | First flight, and gold over town | | 8 |
| 15 | **The scout** | | New, between 8 and 9 |
| 16 | **The kitchen island** | | 9 |
| 17 | Goodnight | | 10 |

The words for beats 1 to 11 are [chapter 1's](../storybook/CH01_THE_HUM.md). What follows is how they play.

**One button.** The press that opens the fridge is the press that lifts the fence. Walking, looking and opening, learned indoors, are the only three things the yard asks for. Every wait finishes by itself.

---

## 1 · The desk

**[CINE]** The garage door comes down, heard from upstairs, and then the kids' voices. Control passes to Dad. Nothing crashes until the SOS lands (Paul, January 1). Dusk outside the bedroom window, going dark as the jobs get done.

**[PLAY]** Three computer jobs, typed: put five lights in order (*go*), close an open bracket, and turn off something he didn't write (*off*). Any key types what Dad means, so nobody has to read or spell. How they work is in [the play-through](../../plans/OPENING_PLAYTHROUGH.md#dads-three-computer-jobs).

**[SFX]** Downstairs, all through it: dinner, a bath, somebody laughing. A cup arrives by his elbow, set down slowly with two hands. Luke comes to the door ("That's four five-more-minutes. I counted."). **[PLAY, optional]** Turn around: the cup was Lyla, and she's left him a tiny screw, standing on its head.

In the third job, the symbol types itself across his screen, and the hum is there, very faint. **[PLAY, optional]** Drink the cup. Nothing starts until he stands up.

## 2 · The stairs, and the picture he takes

**[PLAY]** Walk down. The theater room and dining room are dark, and at the other end of the house a light is moving. Go toward it, through the kitchen. At the corner Dad stops by himself, and the whole playroom is there at once: the sofa, the small TV and the glass door. The TV is low: a cartoon about a snail who drives a bus (ours, original).

**[PLAY]** Look around. Each person you look at does their small thing: Maria picks soil off her elbow, and there's a small pink handprint on the back of her hand. Luna is drawing on her own knee, in one sock. Lyla adds a block, in Dad's old broken headset. Luke pats the empty cushion flat. There's no prompt, no meter and no limit. When you walk on, the picture is taken. **[MUSIC]** The family theme, one guitar.

**[STATE]** `paul_picture_taken = true` (new, PROPOSED). It can't be missed. It returns in the ending's flip-book.

**Why it's here:** it's the last minute of the life they have. The player should want it back.

## 3 · The playroom and the fridge

**[PLAY]** One step in, and the toy piano goes *plink*. Lyla gets hold of his leg. He has her screw in his pocket, and it goes in the hamster. Sit down. Then wander: every person and a few things answer a press (the blocks, the cow cup, the glass door Lyla is looking at). **[HINT 2]** MARIA: "There's a plate for you in the fridge." **[PLAY]** Go back around the corner to the kitchen, and open the fridge. From here the TV and the glass door are out of sight. The call waits for that press, however long it takes, and comes by itself after a good while if nobody presses.

Lyla's "It's *open*" lands here, and nobody listens.

## 4 · The call

**[SFX]** The fridge's hum stops. That's the first sign, and it's a silence. **[CINE]** Every light in the house and the street goes, and the kitchen clock ticks on. The TV sticks on the snail, halfway over its bridge. Dad can't see it. He sees its light shivering on the wall behind the sofa.

**[SFX]** The call comes out of everything with a speaker, each from its own place in the house: static, the hum that's almost a tune, and a voice in it, running out. No word can be understood, and the feeling can. The player can walk about the kitchen through all of it. If they head for the corner, the white light comes before they reach it, so nobody sees the landing as Dad. **[CINE]** On the TV, the picture comes apart into a sky the wrong color, something falling, and **the symbol**. Dad gets it from the kids.

> LUKE (off): "Dad? The snail came apart, and there's a sky, and it's the wrong color. There's something falling down it."
>
> LYLA (off): "There's a circle. With a line in it."

He rubbed that one out upstairs, and it came back.

It cuts off in the middle of a word. **[SFX]** One low steady note goes on in the dark. *(Morrow's note, the Long Note. Nobody knows that yet. See the [villain arc](../VILLAIN_ARC.md).)*

**[STATE]** `a1_signal_seen = true`

**Tone:** an emergency. No jokes from here to beat 11, and no music but the note.

## 5 · The boom, and around the corner

> LYLA (off): "Mama. It's not on the TV anymore."
>
> MARIA (off): "What isn't, baby?"
>
> LYLA (off): "It's *there*."

**[CINE]** The family sees it come down through the glass door. Dad, in the kitchen, sees the wall behind the sofa go white, with four shadows on it. **Never cut to the yard here.** **[PLAY]** One press: Dad shouts "Get down!", and the biggest shadow grabs the other three.

**[SFX] [CAMERA]** **BOOM.** It's the only crash in the opening. The house shakes for about a second and a half, as the [sound list](../../plans/SOUND_LIST.md#the-hum-revised-landing-proposed-sd-189) has it. Dad goes down, cupboards fly open over him, and Lyla's blocks roll out across the kitchen floor. Then one held breath with no sound at all. Then a car alarm, a dog, and Luna crying.

**[PLAY]** **Run around the corner.** First you find them: one heap in front of the sofa, Maria on top, six hands, all fine. Then you see that they're all looking past you, with orange light on their faces. **[PLAY]** Turn around. The glass held. Something is burning at the far end of the yard. **[HINT 3]** Dad runs, and turns, by himself.

> LUKE: "It came down. Dad. It came down right *there*."

Outside, the call starts again: one small voice, in their yard.

> PAUL: "Okay. Everybody stay calm. Everybody behind the sofa, and everybody stay *there*. I'm going to go and see."
>
> LUKE: "You only just got here."

Maria picks up her phone from the counter. **[PLAY]** Get the flashlight out of the kitchen drawer. Its light goes in Luke's hand for a second. Lyla holds out hers, and shuts her fingers on it.

> PAUL: "As long as you can see the light, you know where I am."

## 6 · Dad in the yard

Lines marked ◆ are Paul's own (January 1, SD-204), with only typing slips fixed. Don't rewrite them. **Tone, his words:** "he needs to be a bit more confused". Two adults who don't know what's going on. Nobody is clever.

**[PLAY]** Walk down the yard. It's slow and quiet, with the fire at one end and the family behind the glass at the other. **[STATE]** `a1_backyard_reached = true` → **[SAVE cp_a1_01_backyard]**.

The thing is under the burning fence, and it's calling, and each call is smaller. The symbol is on its side. The fire is small, and the burst sprinkler pipe is already putting it out.

**[PLAY]** Dad takes out his phone. Press anything. It stays black. Maria comes to the open glass door with hers, the kids behind her.

> ◆ MARIA: "Is your phone working? I'm trying to call 911."
>
> ◆ PAUL: "No, my phone isn't working either. I just checked."

**[PLAY]** The fence slips, and the thing makes a hurt sound. Put the flashlight down, take hold of the fence. It won't come. The ribbon stops short of his hand and waits. Keep holding, and it takes hold too, and the plates start up his arm. The kids come out onto the patio.

> ◆ PAUL: "Woah… are you seeing this?"
>
> ◆ PAUL: "Kids, stay back. I don't know what's happening."
>
> ◆ MARIA: "What is that? Are you OK?"
>
> ◆ PAUL: "Uh, I think so… it's all over me."

**[CINE]** It closes over his face.

> ◆ MARIA: "What is that?"
>
> ◆ PAUL: "It's like a suit."

## 6b · Inside the helmet

**[CAMERA]** **First person.** One breath of black. Then the yard lights up from inside, covered in thin bright marks that aren't any writing he knows. They sit on things and slide to keep up when he turns his head.

> ◆ MARIA: "Can you see?"
>
> ◆ PAUL: "Yeah, it's pretty awesome, actually… it's weird, though."

**[PLAY]** Look around. Keep looking at a mark, and it shivers, tries a few shapes and turns into English, with a picture and a chime: fire, water, door. After two or three, the rest follow across the yard. The one by his hands says *lift*. **[HINT 3]** They all turn by themselves.

> ◆ PAUL: "OK, I can read something."

A red line runs from his chest, through the fence, into the thing, and pulses when it does.

> ◆ PAUL: "It seems like the suit is connected to whatever just landed here."

**[PLAY]** Lift. The whole burning fence goes up over his head. **His suit.** **[CAMERA]** Out of the helmet, back to third person, as control passes to Luke.

**What's read and what isn't:** the suit turns *writing* into English tonight. The call itself stays a call until the passenger sings it back in [chapter 2](../storybook/CH02_THE_PASSENGER.md) ([language rule](../LANGUAGE_AND_TRANSLATION.md)). How the view works is in [the play-through](../../plans/OPENING_PLAYTHROUGH.md#inside-dads-helmet).

## 7 · Luke goes to the top

**[CINE]** Luke has stayed back, as he was told. But he can't see Daddy. He can see the flashlight lying in the grass, and next to it something big and black with Daddy's voice.

**[PLAY] You're Luke.** Go around behind the swings, which is further back, and climb the slide. Look out over the whole town, with streaks coming down all over it: one by his school, one across the street. He counts eleven. Lean. He slips, and the four silver limbs catch him. **His suit.**

**[CINE]** Dad turns, and the front of the helmet slides open, so it's his face. With the fence gone, the crack in the thing opens, white fire comes out, and it takes off around the yard like a balloon you've let go of.

## 8 · Maria gets in between

**[CINE]** On the patio with a girl in each hand, Maria is counting. One. Two. Then she hears the third one, and he's in the air. **[PLAY] You're Maria.** Run, and hold up your hands. The shield opens like an umbrella. **Her suit.** The thing bounces off and goes around. Dad grabs it and gets towed. It comes back from behind, where the shield isn't.

## 9 · Luna gets in front of Mama

**[PLAY] You're Luna.** Run across the grass, stand against Mama's legs, and stomp, the same stomp as in the paint this afternoon. The puddle goes pink. The thing spins in it, slower and slower, and stops against her hands. **Her suit.**

> LUNA: "NO! That's MY mama!"

If you wait, the thing circles the yard again. It never arrives before you do.

## 10 · Lyla stands still

**[CINE]** Everybody is shouting and the thing is getting louder. **[PLAY] You're Lyla.** You can only look around. The shouting drops away, the way it did with the headset. **[HINT 1]** By her foot, a small light blinks when the big one does. Press, and her visor comes down and draws a line from the piece to the hole. **Her suit.**

> LYLA: "IT'S OPEN! IT NEEDS THIS ONE!"

**[PLAY]** ***We* do it.** Luke reaches the piece, Maria holds off the fire, Luna holds it still, Paul tries it alone and it won't go. *Tick.* Put your hand on the pile. All five. *Click.* Paul's **Knit Repair** closes the edge.

**[STATE]** `suit_paul`, `suit_luke`, `suit_maria`, `suit_luna` and `suit_lyla`, once each. `core_awake = true`.

## 11 · The wet grass

**[CINE]** The fire's out. The porch lights come back on down the street, in order. Maria counts everybody, twice. The phones come back with them. Maria's still says 911, and she can't think how she'd start: nobody is hurt, and the fire is out. Far off there are sirens, a lot of them, all going somewhere else.

> LUKE: "Dad. That was *awesome*."
>
> PAUL: "It was weird."

**[PLAY]** Try your suit, as anybody, for as long as you like: lift the fence, climb the slide, open the umbrella, splash, look at things. Sit down next to Dad when you're ready. Lyla brings him the flashlight, held straight out in both hands, and keeps it.

> PAUL: "I don't think they were calling us, bud. I think they were calling anybody. We were just the closest."
>
> MARIA: "Well. We're here now."

**[SFX]** Two houses down, a porch door, and a neighbor, never seen:

> NEIGHBOR (off): "Is yours back? Mine just came back. They *all* went."

**Why it's here:** nobody on the street could call anybody, so no help came. The van with the dish doesn't need a call: it's looking for the place where every phone went dead at once. It isn't in the chapter yet, because the van isn't.

## 12 · The half-dragon and the map

The thing unfolds: [A1-02f](A1-00_FIRST_CONTACT.md#a1-02f--five-together-sd-m1-playable)'s picture of half a dragon, Lyla's "Why Daddy?" and "Why is it a robot?". The five glowing spots are gone, because beat 10 is that puzzle now. **[PLAY]** Lyla's scan (`a1_pod_scan_v1`, unchanged) steadies the picture, gives her the first archive card, and opens the town map. LUKE: "That's *our town*. That's where I saw them go!"

**[STATE]** `archive_card_symbol = true`, `suits_complete = true` → **[SAVE cp_a1_02_suits]**

## 13 · The message

**[CINE]** The map folds back, and the Core shows one more thing, the picture that broke up on the TV: a sky the wrong colour, far away. This time it holds still long enough to see gold creeping across that sky like frost across a window. A voice is singing under it, the same almost-tune, breaking up.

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

## 14 · First flight, and gold over town

Unchanged until the top of the flight: the boots light, everyone goes up their own way, five in a line holding hands over the street.

> LUKE: "Higher."
>
> PAUL: "Not tonight, bud."

**[CINE]** Lyla points across town.

> LYLA: "Ooh. Sparkly."

Far off, low over the rooftops, a line of dull gold glints is sweeping across the town in rows, the way a lawnmower goes across a lawn, toward one of the glows. **[PLAY] Lyla's scan** (one press at the glint; **[HINT 3]** everyone points and the scan happens). *Ding.* A new card in her visor: a small gold flying machine, with a dish on its front that ripples when the hum reaches it.

> LYLA: "It's *listening*!"

One scout breaks out of the line and turns, slowly, toward their street.

> CORE (from the yard below, in Paul's own words): "Stay here."
>
> PAUL: "Everybody down. Now. Quiet."

**Why a kid believes it:** Lyla's scan is how they know the gold things hunt by sound; she shows it, nobody has to explain it (P12: Lyla "reveals information about enemies and areas").

**[STATE]** `archive_card_scout = true` (new).

## 15 · The scout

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

## 16 · The kitchen island

**[CINE]** Inside, lights low, blinds down. The Core on its blanket by the playroom's back door, a ribbon of its light running to Dad's computer, which he carried down from upstairs, and the playroom TV a planning station showing the town map with pictures for words. Maria keeps one hand on the Core. The family stands round the kitchen island next door, where they can see the TV through the wide opening.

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
> MARIA: "Everybody's phone went out at once. They're looking for why."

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

## 17 · Goodnight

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
| Why does everybody come out anyway? | Maria came to the door because the phones were dead. Luke couldn't see Dad's face anymore, so he went where he could. Mom ran out because the fire thing was heading for Luke. Luna ran out because it was heading for Mom. |
| Why doesn't somebody call 911? | Every phone on the street was dead. When they came back, the fire was out and nobody was hurt, and the sirens were busy all over town. |
| How can Dad read it? | The suit changed its writing into ours while he looked. |
| Why did it go wild? | The fence had been holding its crack shut, and a piece had fallen off. Put the piece back and it's calm. |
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

- **Length:** the quiet beats (1 to 3 and 11) are as long as the player likes, about two minutes if it plays itself. HUM-01's seven-minute limit would need to rise to about eleven.
- **What goes:** the launch stream, the countdown and its voices, the three close looks (HUM-13) and the walk out holding hands. The full list is in the [January 1 decision](../../decisions/2027-01-01-a-normal-day-and-an-emergency.md#what-the-built-game-still-holds).
- **New beats:** the desk, the stairs, the free minute in the playroom, the fridge, the call from every speaker, the boom, Dad's solo walk, the thing loose in the yard, a turn as each person, "*We* do it", the wet grass, then the message, the scout, the van and hands in.
- **New view:** first person inside Dad's helmet ([what it needs](../../plans/OPENING_PLAYTHROUGH.md#inside-dads-helmet)).
- **New voices:** nearly every line in beats 1 to 11, Paul's own lines (◆) first, the neighbor, and the Core's voice (stage 1, [SD-179](../../decisions/2026-12-28-the-dragon-family-size-and-freedom.md#his-voice-cold-then-warm-sd-179)).
- **New models:** the upstairs desk corner and stairs you can walk, a fridge that opens, the block-sized piece, a cartoon to put on the TV, a gold scout (one of the five Tripo enemy craft may fit; unjudged), the gold sprinkler and bucket, and the white van with a dish.
- **New state and saves:** `paul_picture_taken`, `sos_heard_first`, `core_words`, `archive_card_scout`, `a1_scout_passed`, `challenge_accepted`, `mission_race_available`; one new checkpoint, `cp_a1_02b_scout`. Each applied once and safe to replay, as today.
