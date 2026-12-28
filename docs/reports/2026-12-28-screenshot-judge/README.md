# Screenshot judge, second version

December 28, 2026 · SD-155 · M10 in the [master list](../../plans/MASTER_LIST.md#how-things-are-measured) · [how to use it](../../../tools/screenshot_judge/README.md)

Paul asked for "a screenshot judge: score cloud-build screenshots on lighting, shadow contact and texture detail and compare builds, so asset swaps that score worse get switched off automatically."

The [first one](../2026-12-27-screenshot-judge/README.md) got two of the eight models wrong that blind readers had voted on. It called the losing desk a tie, and it would have switched off an SUV that both readers preferred. This one agrees with all eight votes, and the cloud workflow now runs it by itself.

**Nothing here has run in Unity.** The pictures come from builds made on December 27. No model changed state, so there's nothing new to see in the game.

## The eight models, old shape against new

| Model | Blind vote | First judge | Now | Lighting | Shadow contact | Texture |
| --- | --- | --- | --- | --- | --- | --- |
| Sofa | Won | Wins | **Wins** | 64 → 80 | 78 → 78 | 10 → 42 |
| TV | Won | Wins | **Wins** | 4 → 65 | 100 → 100 | 0 → 8 |
| Desk | Lost | Tie | **Loses** | 82 → 33 | 62 → 62 | 74 → 28 |
| Shelves | Won | Mixed | **Wins** | 66 → 83 | 14 → 14 | 2 → 22 |
| Sedan | Won | Wins | **Wins** | 73 → 90 | 49 → 49 | 27 → 38 |
| SUV | Won | Loses | **Tie** | 76 → 74 | 53 → 53 | 37 → 39 |
| Van | Won | Mixed | **Tie** | 78 → 83 | 75 → 74 | 27 → 26 |
| Fighter | Won | Mixed | **Wins** | 96 → 100 | No floor | 21 → 72 |

The furniture is from [AURORA](../2026-12-27-first-contact-webgl/README.md) in the browser, the rest from [BEACON](../2026-12-27-beacon/README.md) on Windows. All eight are off in normal play, so the desk had nothing to switch off.

![Two pictures of a desk in a dim living room. On the left its wooden top glows orange. On the right the top is so dark that it disappears, though the mug, plant and drawer handles look better.](desk.jpg)

*Left: today's desk. Right: the new one, which loses.*

The new desk's wood picture reflects less than 1% of the light, which is close to black. The bright studio hid that. The next try needs lighter wood, new pictures and a new vote.

## Bump maps were read as colors

Checking the sofa turned up a fault in `NightShiftImport.cs`, the Editor step that brings the eight models in. It left every picture as a color picture, but bump maps and surface maps are numbers. So **every picture of the new sofa, fighter, sedan and van so far has the wrong relief and shine,** those scored above included. They're off in normal play, so nobody has seen it in the game. Drawn outside Unity with the same mistake, the sofa matches AURORA's picture almost exactly (correlation 0.99). Drawn correctly, it doesn't (0.66).

Each picture is now imported as what its model uses it for. The desk, TV, shelves and SUV have no such maps, so the fault doesn't explain the desk. Take new pictures of the other four before the next vote.

## Four street props that are on

The Lenovo filmed one drive twice with the same player, with today's props and with `-oldStreetProps`. In matching frames, the new ones never score worse:

| Prop | Part of the picture | Lighting | Texture | Verdict |
| --- | ---: | --- | --- | --- |
| Garden fence, arriving | 3.3% | 79 → 96 | 87 → 100 | **Wins** |
| Garden fence, inside | 1.6% | 63 → 97 | 84 → 100 | **Wins** |
| Garden fence, leaving | 3.4% | 74 → 98 | 89 → 100 | **Wins** |
| Mailbox | 0.2% | 98 → 100 | 81 → 88 | Too small to count |
| Bin | 0.1% | 97 → 100 | 80 → 80 | Too small to count |
| Street light | 0.2% | 95 → 100 | 85 → 100 | Too small to count |

Film changes colors a little, so these count a pixel as changed from 20 levels out of 255, not the usual 8. The new `street-photos` operation takes a sharp picture of each prop up close. It needs a Windows player built after this change.

## How it decides

- **Only the model counts.** The review cameras' positions are read from the game's own code, so the judge knows which pixels can show the model and where the floor meets it. The first judge guessed.
- **A difference of up to 10 points is a tie, and a loser has to lose by more than 20.** With the first judge's limits, 4 of 26 studio pictures of good models would have lost. None does now: 16 ties, 8 wins and 2 mixed.
- **Spoiled pictures lose.** The tests take the eight real pictures and leave each new model in the dark, burn it out, blur it, or give it a missing material. Taking away the shadow at its foot is tried on the five with enough lit floor in view. Every one loses except the blurred shelves, which come out mixed.
- **A moved camera isn't a fault.** The same view in two builds keeps 73% or more of its outlines in place. Another view or moment kept 55% or less, and two different shots 63% or less. The limit is 68%.

## What happens after a cloud run

A new `judge` job follows `build`, `fetch`, `photos` and `street-photos` on `build/together`. It scores the new pictures beside the older builds'. If a model that's on loses, the job switches it off, runs the checks that read those lists, and commits to `build/together` as "screenshot-judge". It asks Unity for nothing and can't switch anything on. The night shift then refuses to switch that model on until newer pictures do better.

This was tried from picture to switch-off in a copy of the repository: a mailbox painted black was switched off, and `shift.py on` refused to bring it back.

## Checks

| Check | Result | Evidence and limits |
| --- | --- | --- |
| `test_judge.py` | PASS | 21 of 21, on 16 real pictures |
| `judge.py` on six web builds and BEACON | PASS | All eight votes. [Verdicts](../../../tools/screenshot_judge/judged.json) |
| `test_street.py`, `test_shift.py`, `test_stage_unity.py` | PASS | 5, 23 and 6 tests |
| `tools/unity/cloud` tests | PASS | 67, with the street photo mode |
| Import of the real eight models and five props, without Unity | PASS | 10 of 10. Fails without the bump map fix |
| Editor, Windows and web player compiles | PASS | Not a Unity build |
| `street-photos` in a player | NOT TESTED | Needs a new Windows build |
| The `judge` job on GitHub | NOT TESTED | It only runs on `build/together`. Its lookup steps were tried by hand on the real branches |
| The bump map fix in Unity | NOT TESTED | Needs a new build |

Nothing was bought or downloaded, and no cloud build was used.
