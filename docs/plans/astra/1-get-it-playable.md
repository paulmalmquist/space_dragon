# 1. Get it playable

**Run this on the Lenovo, in the Codex app, with Local selected.** Branch: `integrate/story-to-build`. The [shared rules](README.md#rules-every-prompt-shares) apply.

## The goal

Paul can double-click a file on this laptop and play three things with his kids: the journey from home, Luke's Arena with Dad, and the Dogfight. Every scene merged this month gets opened in Unity for the first time since the merge.

## First, check where you are

Last time, this job ran on a Linux cloud machine without Unity. If this isn't Windows with Unity 6000.6.7f1 installed and activated, stop now and tell Paul in one line. Don't prepare anything else.

## Read first

All on `integrate/story-to-build`:

- `docs/reports/2026-12-21-phase-0/README.md`: where Phase 0 stopped.
- `tools/phase0/README.md` and `tools/phase0/windows.md`: the runner is already written.
- Phase 0 in [the handoff](../STORY_TO_BUILD_HANDOFF.md).

## Done looks like

- All eight scenes are set up, tested, built and opened on this laptop with `Run Phase 0.cmd`. The receipts show real Unity test counts and frame times where they now show zeros.
- First-run breaks are fixed, and nothing else. No new features, no polish, no redesign.
- The journey, the Arena and the Dogfight have each been played from start to finish in the built Windows player, not the Editor, and you've watched a recording of each. Where you can't work the controls yourself, run the automatic rehearsal and say so. Write down every place a five-year-old would get stuck.
- Paul has the exact file to double-click for each of the three.

## Check it

Close everything. Start each of the three by following only the instructions you wrote for Paul. If a step needs something you didn't write down, fix the instructions.

## Then stop

This is an owner gate. Don't build on top of these scenes until Paul has played them. In your message, give him the three files in the order to play them, and point him to "When the family plays" in [the plan](../STORY_AND_LEVEL_TESTS.md#4-how-to-test-an-idea-before-building-it).
