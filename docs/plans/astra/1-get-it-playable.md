# 1. Get it playable

**Run this on the Lenovo, in the Codex app, with Local selected.** Checkout: `C:\Projects\sd-phase0`, on `integrate/story-to-build`. The [shared rules](README.md#rules-every-prompt-shares) apply.

## The goal

There's one icon on Paul's desktop, called **Space Dragon**. He double-clicks it, picks a number, and plays this week's version of the journey from home, Luke's Arena with Dad, or the Dogfight.

## First, check where you are

If this isn't Windows with Unity 6000.6.7f1 installed and activated, stop now and tell Paul in one line. Don't prepare anything else.

## Where this stands

- **Your run on Monday, December 21, worked.** Six of the seven games were built here from `d51f877`, and your autopilot played them. The session ended before anything was saved to GitHub, so nobody knew until Claude found them on December 25. [What it left](https://github.com/paulmalmquist/space_dragon/blob/build/together/docs/reports/2026-12-25-one-build/README.md).
- **The Dogfight has never been built in this checkout.** It's one of the three Paul wants most.
- **Everything finished since then is joined on `build/together`.** It passes every check that doesn't need Unity.
- **Drive C had 25 GB free on December 25.** Reuse this checkout. A second one needs its own copy of Unity's library.

## Do it in this order

1. **Take the new version.** Fetch, then `git merge --ff-only origin/build/together`. This checkout matched its last commit exactly on December 25. If Git won't fast-forward, find out why before touching anything.
2. **Keep Monday's games.** Close every game, and any File Explorer window showing `Builds`. Run `node tools/phase0/next.mjs --fresh`. It moves them to `C:\Projects\Space Dragon players`, where they still open.
3. **Make the icon now.** Put a shortcut to `Play Space Dragon.cmd` on the desktop and check that it opens Monday's games. From here on, Paul always has something to play.
4. **Build the Dogfight first,** with `tools/phase0/run-windows.ps1 -Scenes Dogfight`. Then `node tools/phase0/next.mjs --run` builds and rehearses the rest.
5. **Collect the fixes from a whole pass, then rebuild once.** Monday went through four rounds of rebuilding and never got to the Dogfight.
6. **Save as you go, but not in this checkout.** A commit here changes the version you're testing, and the runner starts over. Make a second worktree that holds only `docs/reports`, on a branch called `lenovo/results`. After each game, push a few lines there: built or not, tests passed, autopilot finished or stuck, frame rate. Monday's results were lost because the report was left for last.

Keep the laptop awake while you work without changing Paul's power settings. If he opens a game while you're building, let him play. Wait for him to close it before you time or record anything.

## Done looks like

- All seven games are built from `build/together`, their Unity tests pass, and the receipts show real counts and frame times.
- First-run breaks are fixed, and nothing else. No new features, no polish, no redesign.
- The journey, the Arena and the Dogfight have each been played from start to finish in the built game, and you've watched a recording of each. The automatic rehearsal counts if you say so. Write down every place a five-year-old would get stuck.
- `integrate/story-to-build` is pushed. It's now the last version Unity built. Merge your fixes and `lenovo/results` into `build/together`.

## Check it

Close everything. Start each of the three from the desktop icon, doing only what the menu says. If a step needs something the menu doesn't say, fix the menu.

## Then stop

This is an owner gate. Don't build on top of these scenes until Paul has played them. Tell him the icon is ready and which three to play first. Ask him two things: which part would the kids play again, and where did they get stuck?
