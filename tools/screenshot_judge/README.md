# Screenshot judge

Scores build screenshots on lighting, shadow contact and texture detail, compares each build with the one before, and switches off a new model that looks worse than the shape it replaced. It never switches anything on. That takes a [blind vote](../night_shift/README.md#blind-readers).

[How well it works](../../docs/reports/2026-12-28-screenshot-judge/README.md) · [Verdicts so far](judged.json)

## Run it

The [cloud workflow](../unity/cloud/README.md#the-judge-at-the-end-of-a-run) runs it by itself after `build`, `fetch`, `photos` and `street-photos` on `build/together`. By hand, it takes a checkout of `lenovo/results`, or any folder of pictures with a record beside them:

```sh
python3 tools/screenshot_judge/judge.py <results checkout>/docs/reports/clips --out report.md
python3 tools/screenshot_judge/judge.py <results checkout>/docs/reports/clips --apply   # also switch off losing models
python3 tools/screenshot_judge/test_judge.py -v
```

It needs Python 3.10 or newer, NumPy and Pillow. Without `--apply` it only reports. The records are `first-contact.json`, `slot-review.json`, `street-review.json` and a browser run's own `report.json`.

## What it measures

| Score, 0 to 100 | What it is | What it catches |
| --- | --- | --- |
| Lighting | How much can be seen, neither lost in the dark nor burnt white | Murky or blown-out pictures |
| Shadow contact | How much darker the floor is within 5 cm of the model's foot than 40 to 100 cm away | A model that floats |
| Texture | How much shows detail, not one flat color | Bald surfaces and blurry maps |

## New model against old shape

Both pictures come from one player and one camera. Lighting and texture count only the changed part of the model itself. The floor counts once, as shadow contact. A difference of up to 10 points is a tie.

| Verdict | When | What happens |
| --- | --- | --- |
| WINS | Something is better and nothing is worse | Nothing. Only a vote can switch it on |
| TIE | Nothing differs by more than 10 points | Nothing |
| MIXED | Something is worse, but not by enough to lose | Nothing. Have a look |
| LOSES | What got worse outweighs what got better by more than 20 points, or part of the new model has no material and shows bright pink | With `--apply`, its slot is switched off |

- Only the newest verdict on each model counts, and only if the model in the pictures is the one in the repository now. A model that has changed since needs new pictures.
- `--apply` saves the verdicts in [judged.json](judged.json). `shift.py on` refuses a model that lost, until newer pictures do better. [test_street.py](../night_shift/test_street.py) checks the same on every push.
- **A switch-off changes what players see in the next build.** The judge doesn't pick a code word, so put the change in the next [list of changes](../../docs/plans/quality-loop.md#code-words).

## One build against the next

Shots are matched by name. The report lists what got worse, for a look. It never switches anything because of that: a smooth new model can simply hide something with more detail behind it. If less than 68% of the outlines stay in place, the camera or the moment has changed, and the two aren't compared.

## Limits

- It can't see taste, motion, or a model from any side but the camera's. It isn't a playtest.
- A model that covers too little of the picture isn't scored.
- Shadow contact for whole screenshots is a guess, because nobody records where things stand in them.

## Files

| File | What it's for |
| --- | --- |
| [judge.py](judge.py) | Verdicts, switching off, and the report |
| [looks.py](looks.py) | The three scores |
| [views.py](views.py) | Reads the review cameras from the game's own code, so the two can't drift apart |
| [renders.py](renders.py) | The first judge's scores, unchanged, for the helmet and house workshops, whose limits were set with them |
| [voted](voted) | The eight pairs that blind readers voted on, for the tests |
| [town_visibility.py](town_visibility.py) | Measures lane paint and local road shadows in matched [SD-171 captures](../../docs/reports/2026-12-28-town-drive-defaults.md) |
