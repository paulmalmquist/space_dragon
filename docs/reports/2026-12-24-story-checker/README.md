# Five places to try a change

[Story threads and mission leads](threads.md) · [Seven reading packs](packs/README.md)

**1. Let Lyla rule out the crayon.** [“In the morning”](https://github.com/paulmalmquist/space_dragon/blob/39303514b819c75b7e6a87f884c535f44b5631ff/docs/story/SPACE_DRAGON_FRONT_TO_BACK.md#L324-L326) clashes with [“the same evening they'd left”](https://github.com/paulmalmquist/space_dragon/blob/39303514b819c75b7e6a87f884c535f44b5631ff/docs/story/SPACE_DRAGON_FRONT_TO_BACK.md#L1140-L1152). Match the departure light to the landing. At the crossing, let Lyla shake out the crayon and show that the hands still look frozen. That rules out a jam while preserving the thirty-year surprise.

**2. Keep Maria waving.** [“Even when I'm round the bend?” “Especially then.”](https://github.com/paulmalmquist/space_dragon/blob/39303514b819c75b7e6a87f884c535f44b5631ff/docs/story/SPACE_DRAGON_FRONT_TO_BACK.md#L556-L566) In [“The first time one of the kids flew the dragon solo”](https://github.com/paulmalmquist/space_dragon/blob/39303514b819c75b7e6a87f884c535f44b5631ff/docs/story/SPACE_DRAGON_FRONT_TO_BACK.md#L1202), give that flight to Luke. Stay with Maria and her lantern for a beat after he disappears.

**3. Give the player the crystal.** [“The Caller told them everything, with pictures in a crystal”](https://github.com/paulmalmquist/space_dragon/blob/39303514b819c75b7e6a87f884c535f44b5631ff/docs/story/SPACE_DRAGON_FRONT_TO_BACK.md#L354-L402) opens a long explanation on Lantern Rock. Let the player turn the crystal to find the brother in each picture. Keep the narration moving if they put the controller down. The checker counts 1,030 words here, about seven minutes read aloud.

**4. Let the next world be a question.** [“From here on, every world works the same way”](https://github.com/paulmalmquist/space_dragon/blob/39303514b819c75b7e6a87f884c535f44b5631ff/docs/story/SPACE_DRAGON_FRONT_TO_BACK.md#L412-L416) gives away the five missions before the first one. Keep those paragraphs in the design notes. Try starting the Spires with a place to stop and look before anyone asks for help. In this draft, predicting five missions proves only that someone was listening.

**5. Give the trench a point where the dragon won't fit.** [“Luke rode in the seat beside his father, calling the turns.”](https://github.com/paulmalmquist/space_dragon/blob/39303514b819c75b7e6a87f884c535f44b5631ff/docs/story/SPACE_DRAGON_FRONT_TO_BACK.md#L852-L854) Try Paul's bookmarked roll out of the dragon into suit flight. Let Luke keep calling turns from the cockpit while Dad takes the narrow passage. That would give both players a job through the handoff.

These are suggestions for Paul. The story is unchanged.

<details>
<summary>Evidence, limits and tracking updates</summary>

## Scope

Task 4 · `test/story-checker` · base `be1d594b0f1494454941e792ab99148b617ad11d` · integration first, main second. Linux, Python 3.12.16, standard library only. Changes confined to `tools/story-checker/` and this report folder. SHA-256 of the tested [thread report](threads.md) is `67424a6f73b9fb6534c9159f11466f5c01c228f5c86799c9f38fc69d792b6254`.

**IMPLEMENTED** — One-command draft check, fourteen setup and return pairs, selected inbox directions, single-scene powers and pair moves, named spells, leads by world and across rounds, repeated lines and beats, possible gaps between actions, and a pair of messages per reading stop.

From the repository root run `python3 tools/story-checker/check.py`. With both commits available locally, `python3 tools/story-checker/check.py --test` uses Git to retrieve the two pinned manuscripts. In this cloud workspace I supplied those same two files explicitly. Commands used here follow.

```sh
old=.merge/old/docs/story/SPACE_DRAGON_FRONT_TO_BACK.md
new=.merge/new/docs/story/SPACE_DRAGON_FRONT_TO_BACK.md
python3 tools/story-checker/check.py --test --old "$old" --current "$new"
python3 tools/story-checker/check.py --story "$old"
python3 tools/story-checker/check.py --story "$new"
python3 tools/story-checker/packs.py --check --story "$new"
```

**VERIFIED** — PASS in 1.0 s for both pinned revisions, deterministic reruns, reordered setup, added payoffs and changed leads. On `44b31e6` the store and rematch have no earlier scenes. On `3930351` they link to lines 86 and 254. Both flag the lantern, crayon, Tunnel Run, four spells (Aurela, Calora, Stellume, Domara), Luke on the Hatchery and Luna at the Forge. The first three complete five-trip rounds still balance because rounds cross worlds. Later lead assignments are incomplete. All 14 messages match the source. New names or paraphrases can defeat the patterns. The time estimate includes narration at 150 words per minute.

**REVIEWED** — No human review or playtest. **NOT TESTED** — Blind predictions, fairness, actual attention and controller downtime. Fresh agents here still have repository access. Used the authorized pack fallback. Zero of 35 AI readers run, zero answers to archive. The pack guide includes a verbatim AI answer log and scoring notes. The Landfall cut already includes “Brother. You came home.” Use the Forge cut for the earlier identity guess.

## Tracking updates

SD-150 can record checker coverage and the pending 35 readings. Keep SD-091 bookmarked and SD-134 open. Ask Paul to choose the speaker for the time reveal and which suggestions to pursue. No tracking or story files edited. No deployment or release. Discard this branch to roll back. Remote verification and any CI results are reported separately.

</details>
