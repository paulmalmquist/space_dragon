# Sound workshop

Finds and downloads free, openly licensed recordings on GitHub's own machines, because the channel's
cloud machine can't reach the sound sites. Started for the Dogfight's recorded flight sound (SD-157).

## What runs where

| Step | Where | What |
| --- | --- | --- |
| [discover.py](discover.py) | GitHub, when `DISCOVER` exists | Lists candidates from Wikimedia Commons, OpenGameArt and Kenney with each one's license, author and link. Lines `commons: <words>` in `DISCOVER` narrow a run to those Commons searches |
| [fetch.py](fetch.py) | GitHub, when `sources.json` exists | Downloads each chosen original as served, records its SHA-256, and saves its page so the license can be read later as the site states it |
| [prepare.py](prepare.py) | GitHub, when `PREPARE` exists; any computer with FFmpeg 6.1 and NumPy | Cuts, filters, loops and levels the originals into game cues, from the recipe at the top of the file. `--check` rebuilds them in memory and compares. The cues are Git LFS files, and LFS uploads only work from GitHub's machines, so the workflow makes and saves them |

The [workflow](../../.github/workflows/sound-workshop.yml) runs on pushes to `audio/**` and `claude/**` branches that change this folder, and commits what it found to the branch that ran. Results: `assets/source/audio/open-flight/`.

## Rules

- **Licenses:** CC0, public domain and CC BY only. No share-alike, no non-commercial, nothing that needs an account, sign-up or payment. That rules out Freesound, whose downloads need an account.
- **Public repository:** everything here is public, so only sounds whose license lets anyone pass the file on. The Sonniss GDC bundle doesn't: its license forbids supplying its sounds as files, even edited, so Sonniss stays on the Lenovo.
- **Credit:** every CC BY sound gets its author, title, link and license in the game's credits file and on screen.
- **Read the page:** a scraper can be wrong. Before a sound goes in the game, read the saved page's license and credit notice, as `pages/` keeps them.
