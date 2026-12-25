# 10. The front door

**Run this in the cloud.** Start from `build/together`. Branch: `build/front-door`. The [shared rules](README.md#rules-every-prompt-shares) apply.

## The goal

Today, Space Dragon is seven separate programs. Make it one. A child opens it, presses one big button, does something in the story, and stops. Tomorrow they press the same button, see yesterday's piece on the dragon, hear a little more of the SOS, and know where to go next.

This is Phase 2 of [the handoff](../STORY_TO_BUILD_HANDOFF.md), and [the next milestone](../../../ORDER_OF_OPERATIONS.md): a child coming back tomorrow. It doesn't have to wait for Paul to play the scenes.

**If you've been polishing scenes in the cloud, this replaces that.** More fixes to games nobody has played won't bring the game closer. Leave a scene alone unless it blocks this.

## Read first

- The handoff: components 1 and 2, Phase 1 and Phase 2.
- `tools/unity/campaign/README.md`: the story's memory. It's built, tested, and not yet used by anything.
- [What Monday's Unity run taught us](https://github.com/paulmalmquist/space_dragon/blob/build/together/docs/reports/2026-12-25-one-build/README.md). Commit `2d520b7` matters most: three games opened to an error because their graphics settings were left out of the build. One program holding every scene can hit the same thing.

## What to build

- **The title.** The dragon in the backyard, exactly as far along as this family has built him, and one big button. The first time, it starts the story. After that, it continues it. No reading: the button is a picture.
- **The way in and the way home.** The button opens the right scene that already exists: the opening, the house, the drive, Space Blocks. When the scene ends, you're home. No keyboard shortcuts.
- **The day card.** Between days: a sunrise, and "Day 4."
- **The grown-up corner.** Pause, sound, less motion, controls, and starting over with a question first. The Arena, the Playground, Relay Run and the Dogfight are here as practice. Practice never gives a story reward.
- **The memory behind it.** Progress comes from the campaign core. The scenes keep their own saves for now, and the front door reads what they finished. Don't rewrite them.

Keep each game's own build too. That's how a scene gets tested by itself.

## How to do it without Unity

- Put the rules in plain C# with no `UnityEngine`: which scene comes next, what the title shows, what the day card says, what happens when someone quits halfway. Test those hard.
- Create the title scene from a script, the way `LukePlaygroundScene.cs` does, so nobody edits a scene file by hand.
- Compile everything with the reference projects in `tools/unity`. Add one for the front door if they don't cover it.
- Add it to the Windows runner as one more game, with its own rehearsal: start the story, come home, quit, open it again, continue. The next Lenovo run then builds and checks it with the others.
- Use simple shapes and today's dragon. How it looks comes later.

## Done looks like

- One command on the Lenovo builds one program with every scene in it.
- The rules are tested through a first start, a return the next day, a quit in the middle of anything, a broken save, and the same piece found twice.
- `Play Space Dragon.cmd` lists it first.
- `build/together` has it, with every check passing.

## Check it

- Play the made-up families from the campaign tests through it, Day 1 to the end of Act I. After every quit, Continue lands where they left off, and nothing is ever given twice.
- Turn the words off. Can someone who can't read still start, stop and come back? Say how you checked.

## Then stop

Leave the picture-and-sound judgment to Paul. In your message: what the first two minutes will look like, what the Lenovo has to prove, and the one choice you'd like him to make.
