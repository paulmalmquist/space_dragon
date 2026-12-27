# Cold reading kit

**35 fresh conversations planned. Zero completed.** This workspace gives agents access to the repository, so it cannot supply blind readers. These are messages to paste. No predictions or playtest results have been collected.

## Run one pair

1. Use a fresh chat outside the project, without shared memory, project instructions, repository access, other files or search. Assign the chat a local ID such as `S01-R01`. Do not show it this guide.
2. Copy just the **Before** file into the first message, including the questions. Save the entire first reply before going on.
3. Paste the matching **After** file into that same chat. Save its whole reply separately. If a message would be truncated, use a context large enough for both files and replies. Do not summarize the excerpt.
4. Repeat in a new chat for each of R01 through R05 at each stop. Never reuse a reader at another stop. Keep and flag a contaminated or incomplete run, then replace it with a new ID. Keep model and settings consistent.

| Stop | Last scene included | First message | Second message |
| --- | --- | --- | --- |
| S01 | Day 3, Builder Bugs on guard | [Before](before/S01.md) | [After](after/S01.md) |
| S02 | Lantern Rock, the Caller comes aboard | [Before](before/S02.md) | [After](after/S02.md) |
| S03 | Market Moon, first stamp | [Before](before/S03.md) | [After](after/S03.md) |
| S04 | Hatchery, second stamp | [Before](before/S04.md) | [After](after/S04.md) |
| S05 | Forge, the shipwright finishes tuning the dragon | [Before](before/S05.md) | [After](after/S05.md) |
| S06 | Landfall, the living room glows | [Before](before/S06.md) | [After](after/S06.md) |
| S07 | Landing, the display still reads Day 47 | [Before](before/S07.md) | [After](after/S07.md) |

## Save both replies

Keep one local text file per session. Preserve disagreements, misses and exclusions verbatim. Exclude real names, family observations and account details from the run log. No uploads or child play notes belong here.

```text
AI reader · S__-R__ · model/version ____ · date ____ · settings ____
Eligible / excluded ____    Reason if excluded ____
Before
[full first reply]
After
[full follow-up]
Evaluator
Immediate prediction ____   Evidence in first excerpt ____
Dragon identity ____    Time prediction ____    World-specific prediction ____
Fairness for each event ____    Specific controller wish ____    Attention drift ____
```

## Read the results

Each pair follows the [front-to-back draft](../../../story/SPACE_DRAGON_FRONT_TO_BACK.md) continuously from the Prologue through the explanation on Day 47. The opening guide lists the clues and the villain's motive, so it stays out. The prose itself remains unchanged. Keep these sources of bias visible.

- **S01** asks about Morrow before the story names him. An uncertain answer is appropriate. The narrator also singles out the lingering note and later the heartbeat.
- **S04** tests the next world. The narrator already spells out the five missions, Keep and element at the start of the Market Moon. Count specific guesses about climbing, stopping to look, wonder or wind separately from that formula.
- **S05** tests whether a few readers identify the younger brother by the Forge. Separate “alive” from a precise identity. **S06** includes “Brother. You came home.” It tests recognition after that clue. The narrator's later recap can inflate fairness ratings.
- **S07** tests the time jump. Separate a vague suspicion about the clock from predicting decades or the actual scale. The draft assigns the question to the Hollow, an open story decision.
- For each stop report counts out of eligible first replies, then separate counts for fair, unfair and unclear with earlier evidence. Check if few forecast the identity by S05, almost nobody anticipates decades and almost everyone finds both reveals fair afterward. Five generations can share a model's biases. Only family play can test the experience.

Regenerate with `python3 tools/story-checker/packs.py` from the repository root. Add `--check` to compare all fourteen messages to the draft without rewriting them.
