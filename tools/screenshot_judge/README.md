# Screenshot judge

Scores build screenshots on three things a machine can see, compares builds, and switches off a losing asset swap. It never turns anything on: that still takes a blind vote ([night shift](../night_shift/README.md)).

```sh
git archive origin/lenovo/results docs/reports/clips | tar -x -C /tmp/clips
python3 tools/screenshot_judge/judge.py /tmp/clips/docs/reports/clips --out report.md --json scores.json
python3 tools/screenshot_judge/judge.py /tmp/clips/docs/reports/clips --apply   # also switch off losing swaps that are on
python3 tools/screenshot_judge/test_judge.py -v
```

It reads every folder with a build manifest (`first-contact.json` today: `codeWord`, `commit`, `madeAt`, `screenshots`, and `comparisons` with `slot`, `original`, `candidate`). Needs Python 3.10+, NumPy and Pillow. The caption strip along the bottom is ignored.

| Score (0 to 100) | What it looks at | Catches |
| --- | --- | --- |
| Lighting | Burnt-out and crushed share, the 5th to 95th percentile range, local shape in the mid-tones | Blown-out or murky frames, flat light |
| Shadow contact | Under the lowest strong edge in each column, floor brightness 2 to 10 px below against 18 to 40 px below | A model that floats: no darkening where it meets the floor |
| Texture | Fine detail relative to brightness in 12 px tiles, minus the share of bald (one-colour) tiles; fewer than 20 lit tiles is unmeasured, not zero | Flat untextured surfaces, blurry maps |

- **Builds:** each shot is matched by name across builds, oldest first. A drop of more than 5 points is listed for a look.
- **Swaps:** for an original and candidate from the same camera, only the part of the picture that changed (plus the floor below it) is scored. **LOSES** means worse on at least one score and better on none; **WINS** the reverse; **MIXED** both; **TIE** neither. A LOSE on a slot that is on (`assets/game/night-shift/*.json`, version above 0) is undone with `shift.py undo` when `--apply` is given; otherwise the report says what it would do.

**Limits.** These are pixel measures, not taste, and not a playtest. Shadow contact can mistake a rug edge or a dark base for the bottom of a model. Texture measures detail on screen, not texel density in the files. WebGL captures from the cloud may light differently from Windows. Calibrated only on the synthetic pictures in `test_judge.py` and read against the AURORA living-room pairs by eye.
