# 3. Pretend players, and three fixes to Luke's Arena

**Retired December 27 (master list D13):** done. Don't run this prompt. Kept in place as history, because the generated checklist links some of these files.

**Run this in the cloud.** Branch: `test/pretend-players`. The [shared rules](README.md#rules-every-prompt-shares) apply.

## The goal

A quick tool that plays each level hundreds of times as different kinds of player, and tells us whether the level is really about what it says it's about. Then use it to fix the three things a rough first try found.

## Why

In [the rough try](../../reports/2026-12-24-pretend-players/README.md), a player mashing one button won the battle ring in 16 seconds and never used Dad. A player who ran straight at the vault got through the stealth yard with no stealth. And two out of three presses by the smallest player did nothing. The rules' own tests all pass, because nobody was asking these questions.

## Read first

- The rough try, and `players.mts` beside it.
- `ArenaSimulation.cs`, `ArenaTypes.cs` and `LukeArenaData.cs` in `unity/SpaceDragon/Assets/SpaceDragon/Traversal/Core/`, and `ArenaCoreTests.cs` in its tests.
- The [arena](../../decisions/2026-11-16-lukes-arena-abilities-and-stealth.md) and [sidekick](../../decisions/2026-11-17-lukes-sidekick-and-first-alley-oop.md) decisions.

## Part one: the tool

- It drives the real C# rules, outside Unity. The rough try used the browser copy, so first check whether the C# rules give the same picture.
- Give the players human limits. Include a three-year-old, a five-year-old, a masher, a careful grown-up, a sneaker who uses cover, someone who just runs, someone who does nothing, and two people sharing.
- **The missing-piece test.** Name the one thing each level is about: hiding in the yard, two people in the ring. Take that thing away and play again. If the players do just as well, the level isn't about it yet.
- Also report presses that got no answer, the longest stretch where nothing happened, and whether the smallest player always gets there.
- One command, the same answer every time, under two minutes, and one page in plain words.
- If the Dogfight's rules can be driven the same way, add them. If not, say what's in the way.

## Part two: three fixes, switched off

No person has played the Arena yet, so today's behavior stays the default. Put each fix behind its own setting, off, for Paul to try after he's played it.

1. **Every press gets an answer.** When a press can't do anything yet, the rules still send a small event the game can show and play: a spark, a shrug, Dad's thumbs-up. *Target:* no silent presses, for any player.
2. **The ring is about two.** Alone still wins. Together wins faster, and it's the only way to the third star. *Target:* the masher always finishes and never gets three stars, and the grown-up who uses Dad usually does.
3. **The yard is about hiding.** Running straight at the vault usually gets you noticed and set back gently, and sneaking is the quick way. *Target:* the sneaker beats the runner, and the three-year-old gets there at least as often as today, usually inside two minutes.

Never make it harder for the smallest player to finish.

## Check it

- With the settings off, every existing Arena test passes unchanged, and a run recorded before your change plays back exactly the same.
- Show a before-and-after table for each fix, with every kind of player in it.
