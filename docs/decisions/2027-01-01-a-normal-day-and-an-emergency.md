# Decision: a normal day, a picture Dad takes, and an SOS that's an emergency

**Date:** January 1, 2027 (America/New_York)  
**Tracking:** SD-202, SD-203 · [Inbox](../../ideas/INBOX.md#january-1-2027--a-normal-day-and-an-emergency-sd-202) · [Prologue](../story/storybook/CH00_BEFORE_THE_HUM.md) · [Chapter 1](../story/storybook/CH01_THE_HUM.md) · [Script](../story/scripts/A1-00R_THE_HUM_DAY_1_REVISED.md)  
**Authority:** CONFIRMED for Paul's words below. The girls' suits, Luke's fall, the thing getting loose, the missing piece, the snail and every line are PROPOSED.

## What Paul said (CONFIRMED)

Paul, the space-dragon channel, 11:36 AM ET:

> We’re going to have dad walk down the stairs after a moment coding on the computer to take somewhat of a mental snapshot of his family in the living room/tv room, do something innocuous (maybe a short tutorial command like open the fridge) and then the sos arrives. It should read more like an emergency rather than a cute curiosity. He investigates first , then Luke might escape into see if out of curiosity and Maria runs out to protect which triggers her suit. We would just need to trigger the girls suits. This can breathe to give to player an opportunity to acquaint

And at 11:43 AM ET:

> Rocket launch part can go away. I think the mental portrait of a normal day is what I’m after

And at 11:55 AM ET, shown the scene and asked whether Luna's and Lyla's moments work (SD-203):

> Yeah so from “New Game” play, you assume control of Maria. Walking in third person from kitchen to leave from the garage. She then proceeds to run errands including picking up the kids. Upon returning home from picking up the kids, you assume control of dad in front of the computer. You type a few commands and solve some basic computer tasks. He then walks down the stairs… this connects to the rest of what we’ve decided

We read the "Yeah" as keeping both girls' moments. He didn't say so in so many words. The order of play is his; what Dad types, the three jobs and the handover on the sound of the garage door are PROPOSED ([play-through](../plans/OPENING_PLAYTHROUGH.md)).

And at 12:00 PM ET, told that something crashes in the house as Maria gets in:

> No the crash occurs when you are dad

So the only crash in the opening is the SOS landing, and you're Dad when it happens. The household crash that used to hand control over is gone.

And over the next minutes, putting the scene in his own house:

> And you are in the kitchen when this happens, which is connected to the playroom

> The stairs are near dining room and theater room

> No they are watching tv in the playroom. There is a tv in the play room

> Where they are situated in the couch, they are facing the tv and the glass door revealing the yard.  From dads perspective you can’t see the crash but you jump in to see what’s happened

So the family is in the playroom at the small TV, and the picture Dad takes moves from the stairs to the corner of the kitchen, the first place he can see them all. He's at the fridge for the call and the landing. They see it come down, and he doesn't. Running in to find out is the player's.

## What changed in the story text

- **The prologue is an ordinary afternoon.** The launch, the promise to watch it and Luke's disappointment are gone. What's left is a sock in the coffee, flowers, buckles, a boy up a tree, ice cream soup and porch lights. Maria leaves by the garage, and the garage door coming down when she's home hands you to Dad. The porch lights are seen from the van, and dinner and the bath are heard from his desk. The drama comes from the contrast.
- **You play Dad from his desk to the fence.** The computer is upstairs. From the corner of the kitchen he looks at his family, and the day he missed is all over them: soil, one sock, a leaf. That's the picture.
- **The fridge is the tutorial press,** and the SOS waits for it. The same press lifts the fence.
- **The SOS is a call for help that nobody can mistake.** Every light goes out, and every speaker in the house carries a voice that's running out. Then the boom, fire, and the voice again, small, in their yard. No jokes until everybody is safe.
- **Five suits, each from one act:** Paul won't let go of the fence. Luke goes to the top because the flashlight stopped, and falls. Maria gets between the danger and Luke. Luna gets between it and Maria. Lyla stands still and sees the piece that fell off.
- **Nobody is an enemy.** The thing in the yard is hurt and frightened, and it flies around like a let-go balloon until its piece is back. All five put it back: "*We* do it", from the van's buckle. That replaces the five glowing spots of Five Together.
- **The signal comes through the playroom TV.** They're watching a show about a snail who drives a bus (original to us). It sticks halfway across a bridge.
- **Later chapters:** chapter 7 and its script no longer say the first night's count froze at three. The symbol, the hum, the steady note, the fallen tower and the streaks over town are all still there, so chapters 2, 8, 9 and 10 hold as written. Lyla's "seven" stays as the number she likes.

## The girls' suits, and the other way for each

Both drafted ones stay, on Paul's "Yeah".

| | Kept | Not used |
| --- | --- | --- |
| **Luna** | Gets in front of Mama by herself and stomps; the puddle turns to goo and stops it | Hears that it's crying, walks up and hugs it; the goo is a soft cushion |
| **Lyla** | The only one standing still; sees the missing piece, and her visor shows where it goes | Hums the call back, and it slows down to listen |

## What the built game still holds

Nothing below is changed. The code waits until Paul has read the story.

| Where | What's there | What the new scene needs |
| --- | --- | --- |
| `StoryNight.Room.cs`: `Countdown()`, `Signal()`, `Crash()` | The stream, ten blocks for ten numbers, the freeze at three, the signal and the soft landing | The desk, stairs, free minute, fridge, the call from every speaker, and the boom |
| `StoryNight.Yard.cs`: `WalkOut()`, `UpClose()`, `FanOut()`, `Lift()`, `Shield()` | Everybody walks out holding hands, three close looks, the fence, Maria's shield around a startled Luna | Dad alone, then the order Paul, Luke, Maria |
| `StoryNight.Climb.cs`: `Climb()`, `Slip()`, `Puddle()` | Luke climbs to watch the streaks and slips; Luna stomps and slides to the pod | The climb and slip can stay. The puddle becomes Luna in front of Mama |
| `StoryNight.Pod.cs`: `Unfold()`, `Scan()` | The pod opens, Lyla's visor comes down on her "why?", the scan | Her visor comes down earlier, on the missing piece. The scan stays |
| `stream.reel`, `signal.reel` and [`pictures.py`](../../tools/story/pictures.py) | The launch film and the broken picture | A short cartoon loop. The signal film can stay if its first frames change |
| [`lines.json`](../../tools/story/cfg/lines.json), `lines.txt` and the packed voices | The narrator's `n01` and `n02`; the stream voice `s10`, `s03`; the count, `c10a` to `c03d` and `y7a` to `y7c`; `l00` | Cut or rewrite. Most of `l01` to `l17`, `p01` to `p18`, `m01` to `m15` and `u11` go too. "We were just the closest", "We're here now", "That's new", "Let's not say it yet", "It's singing" and the two robot lines survive |
| The sound pack | `stream`, the launch crowd | Goes. The call needs a real voice in it, in distress, with no words |
| `tools/story/set_room.py`, `room.sds` | The family is in the playroom with the small TV. 11 boxes ([what removing them takes](2027-01-01-no-boxes-and-dad-at-work.md#what-the-built-house-still-holds)) | They stay in the playroom at the small TV. The sofa turns to face the glass door as well, the kitchen's view of that door is closed off, and the upstairs desk is added |
| The chapter's tests and timing (HUM-01, HUM-05, HUM-13, and the eleven timed beats) | They expect a countdown, and three close looks | New beats and limits |
| The browser lab's First Contact | A launch countdown of its own | Left as history |

## What it supersedes

- The launch stream and countdown in A1-00a, and the "Go see, together!" walk in A1-00c.
- The three close looks (SD-165) as a calm scene. Three of their facts stay: the same shape as the screen, it's hurt, and it wasn't meant for them.
- The December reveal order and triggers for Maria, Luna and Lyla in [suit reveals](../story/SUIT_REVEALS_AND_STARTING_ABILITIES.md). The suits and abilities don't change.
- From the [December 29 decision](2026-12-29-the-hum-why-home-is-unsafe.md): only how the family ends up in the yard. The boom, Dad going first and why home isn't safe all stand.

## Still open

- Whether you play one turn as each person for their suit, as drafted, or stay Dad throughout.
- Why home isn't safe (beats 13 to 17) joins chapter 1 once Paul keeps it.
