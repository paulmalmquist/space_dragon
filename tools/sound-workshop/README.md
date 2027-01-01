# Sound workshop

Finds and downloads free, openly licensed recordings on GitHub's own machines, because the channel's
cloud machine can't reach the sound sites. Started for the Dogfight's recorded flight sound (SD-157).

## What runs where

| Step | Where | What |
| --- | --- | --- |
| [discover.py](discover.py) | GitHub, when `DISCOVER` exists | Lists candidates from Wikimedia Commons, OpenGameArt and Kenney with each one's license, author and link. Lines `commons: <words>` in `DISCOVER` narrow a run to those Commons searches |
| [fetch.py](fetch.py) | GitHub, when `sources.json` exists | Downloads each chosen original as served, records its SHA-256, and saves its page so the license can be read later as the site states it |
| [prepare_combat.py](prepare_combat.py) | Any computer with FFmpeg and NumPy | Designs the Dogfight combat set (SD-187) from `assets/source/audio/open-combat/raw`: layers cut from several originals, pitched, filtered, panned and levelled into 22 cues for Unity's Resources. Reads the plain Ogg copies in `raw/listen/` where an original is in Git LFS, so it runs here too. `--check` rebuilds and compares |
| [prepare_play.py](prepare_play.py) | Any computer with FFmpeg and NumPy | Designs Luke's Playground and Arena sounds (SD-187) from `assets/source/audio/open-play/raw` with the same layer engine, into `Playground/Runtime/Resources/PlaygroundSound`. `--check` rebuilds and compares |
| [prepare.py](prepare.py) | GitHub, when `PREPARE` exists; any computer with FFmpeg 6.1 and NumPy | Cuts, filters, loops and levels the originals into game cues, from the recipe at the top of the file. `--check` rebuilds them in memory and compares. The cues are Git LFS files, and LFS uploads only work from GitHub's machines, so the workflow makes and saves them |

`DISCOVER` may also hold `set: <name>` with `oga:`, `oga-page:` and `kenney:` lines: that run searches those and writes `assets/source/audio/open-<name>/discovered.json`. A `sources-combat.json` here makes the next run download that list to `open-combat/raw` with listening copies; after a download it moves to `assets/source/audio/open-combat/sources.json`, so later runs don't fetch it again. Packs can be kept whole with `"members": "*"` (sounds only, up to 40 MB); originals a set doesn't use are removed afterwards, and the fetch receipt keeps their hashes.

The [workflow](../../.github/workflows/sound-workshop.yml) runs on pushes to `audio/**` and `claude/**` branches that change this folder, and commits what it found to the branch that ran. Results: `assets/source/audio/open-flight/`.

## Rules

- **Licenses:** CC0, public domain and CC BY only. No share-alike, no non-commercial, nothing that needs an account, sign-up or payment. That rules out Freesound, whose downloads need an account.
- **Public repository:** everything here is public, so only sounds whose license lets anyone pass the file on. The Sonniss GDC bundle doesn't: its license forbids supplying its sounds as files, even edited, so Sonniss stays on the Lenovo. (Paul, December 27: licensed packs are fine in this repository, so the five Sonniss cues already here can stay; new sets still prefer CC0 so the game needs no extra on-screen credit.)
- **Credit:** every CC BY sound gets its author, title, link and license in the game's credits file and on screen.
- **Read the page:** a scraper can be wrong. Before a sound goes in the game, read the saved page's license and credit notice, as `pages/` keeps them.

**Storage rule (December 29):** the workshop no longer commits raw WAV, FLAC or AIFF originals, because they go to Git LFS. Only each original's plain Ogg listening copy (`raw/listen/`), its saved page and its SHA-256 in `fetch-receipt.json` are kept, and the prepare scripts read the listening copy. Trim and encode locally; commit only the small finished files.
