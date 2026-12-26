# Open flight recordings (SD-157)

The originals behind the Dogfight's recorded flight sound, downloaded on December 26, 2026 by the
[sound workshop](../../../../tools/sound-workshop/README.md) on GitHub's machines.

- `raw/`: the five originals as their sites served them, `raw/fetch-receipt.json` with each SHA-256, and `raw/pages/` with each source page as served that day.
- `cues.json`: what each game cue was cut from, how, and what it measures (length, peak, loudness, the seam of each loop).
- `discovered.json` and `discovered-commons.json`: the 215 candidates that were listed (100 on Wikimedia Commons, 115 OpenGameArt pages), with licenses as listed. A listing is a lead, not a license check.

| Cue | Original | License as read on the page |
| --- | --- | --- |
| engine-loop | Work With Sounds / Torsten Nilsson, Saab J35D Draken start and taxi (Wikimedia Commons) | CC BY 4.0 |
| roll-air | Work With Sounds / Torsten Nilsson, Saab J35D Draken passing two times (Wikimedia Commons) | CC BY 4.0 |
| air-fast-loop | Flixberry Entertainment, Strong Wind Blowing (OpenGameArt) | CC BY 3.0 or CC BY 4.0; used under 4.0 |
| air-slow-loop | Tsorthan Grove, Storm Arwen 2022 (OpenGameArt) | CC0 today; an earlier copy listed CC BY 4.0, so it is credited as CC BY 4.0 |
| brake-air | 0new4y, Compressed Gas Leak SFX (OpenGameArt) | CC0 |

Considered and set aside: the Sonniss GDC 2026 bundle (its license forbids supplying the sounds as files in this public repository), Freesound (downloads need an account), and Kenney's packs (the download links weren't on the pages the workshop read). Candidates kept for later: an InspectorJ Boeing fly-by (CC BY 4.0) and the Japan Ministry of Defense radar detection tones (CC BY 4.0), which could become real lock and missile warnings.

Human listening is NOT REVIEWED. These files are in the repository only; they reach the game when the Lenovo rebuilds the Dogfight ([prompt 14](../../../../docs/plans/astra/14-hear-the-recorded-flight.md)).
