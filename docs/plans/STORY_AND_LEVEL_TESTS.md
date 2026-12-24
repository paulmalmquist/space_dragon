# Better story, better levels, and how to test them

**For:** Paul, then Astra. **Written:** December 24, 2026, against `main@44b31e6` and `integrate/story-to-build@d51f877`.
**Tracking:** SD-150 ([inbox](../../ideas/INBOX.md#december-24-2026--better-story-tests-and-levels-sd-150)).
**Status:** the request is CONFIRMED. Every idea, level and test here is PROPOSED until Paul picks. Nothing here changes canon.

**Owner request (verbatim, December 24, 2026):**

> Let's read through the existing narrative plan and my commands and figure out some better approaches to story telling, more involved testing of the ideas and more interesting levels. Please propose those tests and changes to code as prompts I can fly into Astra 6.3

## The short version

- **The story tells its best ideas. The player should be doing them.** Five changes below fix that, starting with one button that carries the whole theme.
- **The four middle worlds have the same shape.** Below, each one gets its own.
- **Nothing yet tests whether an idea is fun, only whether the code runs.** There's a four-step way to find out. It starts with a bedtime story and ends in Unity.
- **[Seven prompts for Astra](astra/README.md)** do the work. Five can go now.

## 1. What reading it all again turned up

**It explains where it should let you play.**

- At Lantern Rock, the Caller explains the whole universe in about 1,000 words. That's close to seven minutes read aloud, with nothing for the player to do.
- Morrow tempts everyone in the family, but only in dialogue. The kid holding the controller never gets a real offer.

**The worlds are interchangeable parts.** All four run the same way. A great measuring machine meets something human that it can't measure, and cracks. A star-dragon wakes and the suits learn an element. Usually Morrow asks a puzzled question, and someone in the family answers. "Take the approved route. It's safest" turns up nearly word for word on two of them. That's how Morrow would build worlds. Earth doesn't have the problem, because every place there has its own trick.

**Good things get set up and then dropped.**

| Set up | What happened to it |
| --- | --- |
| Paul's Tunnel Run (SD-091) | Missing. The dragon flies the Forge trench instead. |
| Dad's blade (SD-149) | Shown on the first night, then half a sentence at the Forge. No duel anywhere. |
| The twins' link (SD-141), Luna's Unplug (SD-143) and Luke's stealth (SD-140) | One scene each |
| Maria's spells | Four of them (*Aurela*, *Calora*, *Stellume* and *Domara*) are learned and never used again |
| Maria's promise to make Luke a lantern and keep waving, "*especially*" round the bend | Never kept, in either ending |
| The crayon in the kitchen clock | Planted twice, and never matters |
| Everyone leads one mission per round | Luke never leads on the Hatchery, and Luna never leads at the Forge |

**Testing checks the code, not the idea.** At last count, 445 C# and 448 Node tests passed. The playtest with the kids that Paul asked for on October 29 (SD-018) is still marked "planned," and nobody has run the merged Unity scenes yet.

So I tried something quick: [made-up players with simple habits](../reports/2026-12-24-pretend-players/README.md), playing Luke's Arena 100 times each.

- **One button wins the battle ring.** Mashing it clears the ring in about 16 seconds, faster than a careful grown-up, and usually earns three stars. That player never uses Dad.
- **The stealth yard doesn't need stealth.** Running straight at the vault with no buttons works every time, usually in about 7 seconds.
- **About two of every three presses by the smallest player do nothing.**
- **The good news:** that smallest player still finishes the ring 99 times out of 100. So do two people sharing, where one moves and the other has a single button.

## 2. Five better ways to tell it

### One button for the whole game: the Hand

The story is already about hands. Luke holds Paul's in the dark on the first night. He holds his out to Maria at the edge of the school roof. He grabs hers on the giant scale, and the gold falls off. Twice her hands come up to take the wobbling lantern, and twice she puts them down. At the very end, the parents let time pass by opening their hands. Only the controls never noticed.

So make it the sidekick button, which is still undecided. Press it near someone and you take their hand: your light is brighter, you're safer, and a touch frees anyone who's held. Press it again and you let go. That's "Go!", and they do the thing only they can do. (Toy box one checks whether pressing twice or holding the button down is easier for small hands.)

- **First night:** five people in the dark, and the light grows with every hand.
- **The grocery store:** letting go of Luke *is* the scene. Three seconds of nothing. Then: "*GOT IT!*"
- **Lantern Rock:** you play the legend, as Morrow, holding the note. Everything you love stops leaving. It's lovely, and then it's very quiet. When you let go, the Caller says, "He didn't." That's one minute instead of seven.
- **The lantern:** Luke wobbles, and the button is right there. The brave thing is not to press it.
- **The ending:** it's the only button that still works.

*Why it's better:* a three-year-old learns the whole theme with one thumb in the first five minutes, and nobody has to explain the ending.

### The Offer

A gold helper offers to do the player's job: "*Let me do that for you.*" Step back, and it really does it, perfectly. But that stall stays gold and makes no sound. Every stall you fix yourself adds its sound to the street's song, so by the end you can hear the holes. You can always go back and do it by hand.

*Why it's better:* Paul asked for more loss of critical thinking (SD-131). This is the player's own, and they find it by ear, with no lecture.

*The rule that keeps it kind:* Morrow only offers to do what you can already do. The dragon's help only comes for what you can't do yet, and it does it *with* you. A kid who needs help never gets the gold version.

### Real or copy?

World after world, Morrow asks why the family does what it does, and they show him. Today he only wonders about the answer. He should **use** it: the next world holds a gold copy of what you taught him, and you have to spot it.

| What he learned | The copy on the next world | How you can tell |
| --- | --- | --- |
| **Market Moon:** Luna gives first, "So she'd be my friend." | **Hatchery:** a present waiting for each of you | They're all the same |
| **Hatchery:** "I'd want someone to sit up with mine." | **Spires:** something crying, up the wrong path | It doesn't notice when you come close |
| **Spires:** Luke stops because "It's pretty." | **Forge:** a window with the best view ever | It never changes |
| **Forge:** being scared, and doing it anyway | **Viera:** Morrow says he's afraid | **This one is real.** A machine can't be afraid, so he isn't all machine. |

*Why it's better:* the villain gets cleverer because of you. Every world gets a puzzle that needs no reading. And the finale becomes the last round of a game the player has practiced for four worlds: after all those fakes, you find the one scale on him that isn't gold.

### Ask the dragon his name

On the Market Moon, the kids learn that gold can only tell you its job. ("What's your name?" "*Merchant.*") The dragon's long, boring official name is only a job too: Lane-Bearer, Herald, Fifth Vessel. That clue has been sitting there since Day 3.

So when he goes still on Viera, let the player ask him. The grand recording plays, and Lyla says, "That's not a *name*. That's a *job*." Then she looks inside. He can't answer yet. Three days later, the family sings and then goes quiet all together. In that silence, a voice nobody has heard before answers from the landing field: "…*Space Dragon.*" Then the gold cracks.

*Why it's better:* today Rook explains who the dragon is in one long paragraph. This way a five-year-old can get there before the grown-ups do. It works with either version of SD-146.

### Keep the promises

- **The wave.** On grown Luke's first solo flight, a lantern hangs on the front of the dragon, and Maria waves. The game never says when to stop. If you're still waving after he's round the bend, a small light blinks back.
- **"I want to turn six."** The lost years start with six candles.
- **The crayon.** Whenever somebody notices the stopped clock, somebody says, "It's the crayon." On the last day, Lyla takes the crayon out, and nothing changes. It was never the crayon.
- **Unplug.** On Day 3, Luna learns you can unplug a machine with nobody inside. At the end, the Hollow is the one gold machine with nobody inside. After she pats her chest and answers it, grown Luna walks around the back, finds the plug and pulls it. *Boop.* "Unplugged it," says Luna.

*Why it's better:* the kids who remember get rewarded for remembering, and each payoff costs a line or two.

## 3. A different shape for every world

- **Earth: keep it.** Every place has its own trick, seen from the leader's height: under the shelves with Luna, lost in the warehouse with only the kids' voices for a map, steering Dad by the helmet when you can't see.
- **Market Moon: a street you put back together.** Each stall you fix adds its sound. By Mission 5 the street plays a song, and you can hear which parts you did.
- **Hatchery: one egg.** In Mission 1 you pick up one cold egg, and you carry it through all five. It hums when you sing. Its schedule says NOT APPROVED. In Mission 5, the first egg to hatch is yours. So when Morrow asks, "It was not your egg. Why did you sit up with it?", he's asking about something *you* did. Luke should lead that one: he's been taking night shifts since Lantern Rock.
- **Climbing Spires: one mountain.** One climb with five camps, and the top in sight from the first step. Almost no fighting. A lift waits at every camp, and it really would take you up. Then one long glide back down, past everything you climbed.
- **Forge Ring: the level that learns you.** The Certainty Engine says it has worked out every move you'll make. Let it really do that. It watches which way you dodge and which door you pick, and it gets there first. You beat it by surprising it, or by handing the controller to somebody else, because it learned *you*, not your sister. Luna should lead the first mission, as the one person it can't predict. And Paul's Tunnel Run goes here: the dragon doesn't fit, so Dad goes alone.
- **Viera: the Night Watch.** The dragon won't wake. The family is asleep in the glow of Lyla's living room, and gold things keep walking in out of the dark to "look after" him. Dad stands in front of the light with his blade. He never hurries. Everyone he frees sits down by the light to keep watch with him, so the circle grows. Near dawn, Luke comes out: "My turn." And Dad, who always says *let me do that for you*, sits down.
- **The Departure Halls: unfinished goodbyes.** A terminal full of people stopped mid-hug. You finish each goodbye with the Hand. Some need holding a moment longer, and some need letting go.
- **The Rest Garden: loud, then quiet.** Everyone in the real room gets as loud as they can, and it isn't enough. Then everyone has to go completely silent, together, for five seconds. A button does the same job for anyone who wants it.

## 4. How to test an idea before building it

Four steps, cheapest first. An idea moves on only when it passes the step before.

1. **Bedtime.** Read a chapter aloud and stop before the end. "What happens next?" In the morning: "What do you remember?" It's free, and it needs no computer. A good first one is the dragon's long official name in [chapter 3](../story/storybook/CH03_SPACE_BLOCKS.md): whichever kid interrupts it first is the one who names the dragon. That settles an open question.
2. **Cold readers and pretend players.** Fresh AI sessions read the story only up to a certain page, then guess what's coming. Little programs play each level hundreds of times. Neither can say what's fun, but they find twists that aren't fair and levels that don't need the thing they're about.
3. **Toys.** Two- or three-minute throwaway games in a browser, each testing one idea two ways. This is where the kids decide.
4. **Unity.** Only the ideas somebody asked to play again.

**When the family plays,** ten minutes is plenty:

- Say only "Let's see what happens," and don't explain for the first two minutes.
- Mark what you see: laughed, confused, asked a question, wanted help, wandered off.
- Stop while they still want more, and ask, "Again?"
- The next day, ask, "What do you remember?"

Notes stay on the family's computer, with no names and no video.

### What would change our minds

| Idea | The question | Keep it if | Change it or cut it if |
| --- | --- | --- | --- |
| The Hand | Do they take a hand without being told? | They reach for it in the dark, and let go to send someone | They never touch it, or can't steer while using it |
| The Offer | Do they notice the silence? | They go back and fix one on their own | Nobody hears it, or somebody feels told off |
| Loud, then quiet | Does the room really go quiet? | They shush each other | The microphone is fussy, or someone hates the noise |
| Real or copy? | Can they say how they knew? | "It's not looking at me!" | They guess |
| One egg | Is it tender, or a chore? | They talk to it | They leave it behind and don't care |
| The level that learns you | Do they see that it's watching? | They start trying to trick it | It feels unfair |
| Two seats | Does the little one know they helped? | "I did that!" | They put the button down |
| The Night Watch | Which feels stronger, running or walking? | Paul wants to go again right away | It needs explaining |

The Spires' mountain isn't on the list. Its lift is the same temptation as the Offer, and the climb itself needs Luke's real movement in Unity to judge.

**What to expect from kids this age.** A [study for Nick Jr.](https://gamestudies.org/1001/articles/bryant_akerman_drell) watched 26 children, ages three to five, play at home. They needed big targets, one control at a time and one step at a time, and they skipped instructions. They loved yelling and blowing into a microphone. Tapping in time frustrated them, so chapter 10's "hum along by tapping on the beat" should become "hum whenever you like."

## 5. The prompts

Each one is short on purpose. Astra 6.3 works best when it's told the outcome, the limits and how to check the result, and is then left to choose the approach. [How to send them, and the rules they share](astra/README.md).

| # | Prompt | Where | When |
| --- | --- | --- | --- |
| 1 | [Get it playable](astra/1-get-it-playable.md) | The Lenovo | Now |
| 2 | [Toy box one](astra/2-toy-box-one.md): the Hand, the Offer, loud and quiet | Cloud | Built. [Play it](https://space-dragon-production.up.railway.app) on any phone, tablet or computer |
| 3 | [Pretend players](astra/3-pretend-players.md), and three fixes to Luke's Arena | Cloud | Now |
| 4 | [Cold readers](astra/4-cold-readers.md) and a story checker | Cloud | Now |
| 5 | [The story's memory](astra/5-story-memory.md): a save that remembers what this family did | Cloud | Now |
| 6 | [Toy box two](astra/6-toy-box-two.md): one egg, real or copy, the level that learns you, two seats | Cloud | After the family plays toy box one |
| 7 | [The Night Watch](astra/7-night-watch.md) | The Lenovo | After Paul plays the scenes from prompt 1 and says go |

## 6. What only Paul can decide

1. **Which story changes go in.** They're independent: all five, some or none. The Hand is the one to test first, because it settles the open sidekick button and everything else can lean on it.
2. **Browser toys.** Unity owns the game (SD-110). These are throwaway tests that never get ported. Sending prompt 2 is the OK.
3. **The microphone.** It measures loudness only, it's never recorded, and it's off until a grown-up turns it on. The toy tries it. The game would need a separate yes.
4. **A second seat.** Two people on one couch isn't approved yet ([combat design](../gameplay/COMBAT_SYSTEM.md) §10). The toy tries it. The game would need a separate yes.
5. **When the Night Watch starts.**

## Sources

- Bryant, Akerman and Drell, [a study of preschoolers playing Nintendo DS games](https://gamestudies.org/1001/articles/bryant_akerman_drell), Game Studies: what three- to five-year-olds can and can't do with controls.
- [Automated playtesting with procedural personas](https://arxiv.org/abs/1802.06881): the idea behind the pretend players.
- [The Fun Toolkit](https://experience.aalto.fi/fun-toolkit/): one of its tools simply asks children whether they'd do it again.
- OpenAI's [guide to GPT-6.3 Astra](https://developers.openai.com/api/docs/guides/latest-model/gpt-6.3-astra) and [Codex app modes](https://developers.openai.com/codex/app/features): how the prompts are written and where they run.
