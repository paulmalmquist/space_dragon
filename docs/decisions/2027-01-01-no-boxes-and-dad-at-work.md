# Decision: Dad works at home that afternoon, no boxes in the house, and the move is only hinted at

**Date:** January 1, 2027 (America/New_York)  
**Tracking:** SD-201 · [Inbox](../../ideas/INBOX.md#january-1-2027--dad-at-home-and-no-boxes-sd-201) · [Prologue](../story/storybook/CH00_BEFORE_THE_HUM.md) (SD-200)  
**Authority:** CONFIRMED for Paul's words below. What Dad is working on, the calls, the computer's trouble and every line are PROPOSED. What hurts Luke in the afternoon is our pick too.

## What Paul said (CONFIRMED)

Paul, the space-dragon channel, 11:11 AM ET, answering what should hurt most in the prologue:

> Dad is working on the computer during this time and we can introduce either phone calls or whatever to set the stage more. I also don’t want boxes in the house.

And at 11:13 AM ET:

> The family will gather later after dads done with work

And at 11:29 AM ET, asked whether the family's move should stay:

> The family move can be implied in conversation

## What changed in the story text

- **Prologue:** Dad is at home on the computer all afternoon. Three calls to Maria set the stage: the computer sticks and makes a noise, it gets worse and six o'clock looks doubtful, and then "I don't think I'm going to make the rocket", which Luke overhears. The computer's trouble is the SOS getting close, so the call for help is what nearly breaks Dad's promise. It lets go by itself just before the family gathers. Maria and the kids come home while he's still working, and everyone gathers once he's done.
- **The move is only implied.** In the prologue: "they're not going to care if there are flowers", Luna's "The new one too?" and Luke's "the other house". No truck, no date, no announcement. Chapter 1 drops its sentences about the truck and "somebody else's", and keeps "Nobody talked about that much." The first plain words are the neighbor's in chapter 8 ("I heard you're moving"), and Maria's in chapter 9.
- **No moving boxes** in chapters 1 and 9, both Day 1 scripts, the front-to-back story, the machine god draft, family arcs, the storybook index or the sound list. In the boom, toys rattle off a shelf where the boxes slumped.
- **Maria's line in chapter 9** was "We were already packed." It's now "We were already leaving."
- Dated reports, and the December 19 decision's history, keep their old words.

## What the built house still holds

Nothing below is changed yet. The code waits until Paul has read the story.

| Where | What's there | What removing it takes |
| --- | --- | --- |
| [`set_room.py`](../../tools/story/set_room.py), The Hum's playroom | 11 cardboard boxes in four piles, with painted labels (KITCHEN, BOOKS and so on), and a framed picture on the floor beside them | Delete the boxes and labels, and hang the picture or drop it. Check the corners they filled and the long-lens shots |
| [`paint_room.py`](../../tools/story/paint_room.py), `cfg/room.json` | The six label pictures and the box materials | Delete with the boxes |
| `unity/SpaceDragon/StoryData/room.sds` | The boxes are baked into the room, with their shadows | One rebake of the room ([how](../plans/HOUSE_LAYOUT.md#the-hum-pass-done-december-29)); they can't be hidden in Unity |
| `tools/story/cfg/lines.json`, `StoryData/lines.txt` and the packed sounds: narrator line `n02` | "Half the house was already in boxes. Soon it would be somebody else's. Nobody talked about that much. Tonight, there was a rocket." It's voiced | Reword and re-voice one line with its caption. Draft: "This was the house where Luke learned to walk. Nobody talked about that much. Tonight, there was a rocket." |
| `StoryNight.Room.cs` | One code comment says "past the boxes" | Reword |
| [Reference pictures](../reports/2026-12-29-hum-rooms/README.md) | The boxes show in the playroom views | Retake after the rebake |

The older First Contact room has no moving boxes. The browser garage has a few storage cartons beside the ladder; they're ordinary garage storage, and left alone.

After the room changes, one Windows build has to show it. That goes in the next shared build, not one of its own.

## Still open

- What Dad's work is. Drafted as long rows of numbers, because [chapter 7](../story/storybook/CH07_COUNTDOWN.md) has him at a rocket test site.
