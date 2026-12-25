# Finished work goes into one build

December 25, 2026 · SD-154 · [Inbox](../../ideas/INBOX.md#december-25-2026--one-build-and-the-lenovo-sd-154) · [What was checked](https://github.com/paulmalmquist/space_dragon/blob/build/together/docs/reports/2026-12-25-one-build/README.md) · [The prompts](../plans/astra/README.md)

> What are we up to now? Did you see what Astra pushed? Any improvements to workflow and progressing the game development

And nine minutes later:

> Lenovo on

## What Paul asked for (CONFIRMED)

Better ways of working, and a game that moves forward. How to do that was left open. What follows is Claude's choice, and Paul can change any of it.

## What was wrong

- **Eight finished branches, and no game with all of them in it.** The prompts told Astra to push a branch and merge it into nothing. Good work piled up where nobody could play it.
- **Astra ran out of jobs it was allowed to do.** Everything left on the list waited for Paul to play or for Unity. So it polished rare cases in scenes nobody had played.
- **Monday's Unity run went unheard.** Astra built six of the seven Windows games on the Lenovo on December 21, and its autopilot played them. The report was saved for last, and the session ended first.

## What changes (PROPOSED, and in use)

1. **One shared build.** Finished work that passes every check is merged into `build/together`, by whoever finished it. Changes to how the game plays or looks still go in switched off, for Paul to pick.
2. **The Lenovo has the last word.** `integrate/story-to-build` moves forward only when Unity has built the version there and its autopilot has played it.
3. **Always something to play.** One desktop icon opens the newest finished version of each game. While new ones build, it opens the last ones.
4. **Save as you go.** A short result is pushed after each piece of work.
5. **Next is one game, not better pieces.** [Prompt 10](../plans/astra/10-the-front-door.md) puts the seven programs behind one title screen that remembers where the family left off.

It replaces two older lines: "Don't merge it into anything. Paul decides after reading your report" in the prompts, and the night shift's rule that new art merges into `integrate/story-to-build`. New art now goes to `build/together`, still switched off.

## What doesn't change

- `main`, releases, publishing, money and new accounts are Paul's.
- Nobody builds new story or level work on top of a scene until Paul has played it. The front door doesn't. It only opens the scenes and brings you home.
- Nothing about the children leaves the family's computer.

## How to undo it

The branches that were joined are still there, unchanged. The version Unity built on Monday is commit `d51f877`.
