# Voice workshop

Speaks new chapter-one lines on GitHub's own machines and adds them to `unity/SpaceDragon/StoryData/sounds.snd`, without remaking the rest of the pack. The channel's cloud machine can't reach Hugging Face, where the Kokoro voice model lives, so the [workflow](../../../.github/workflows/voice-workshop.yml) does it.

| Step | What |
| --- | --- |
| Write the line | Add it to [`cfg/lines.json`](../cfg/lines.json) for the voice and to `StoryData/lines.txt` for the words on screen |
| Name it here | Put its id in [`VOICES`](VOICES). Pushing that change to a `claude/**` or `audio/**` branch starts the run |
| The run | [`voices.py`](../voices.py) speaks only those ids with the same stock voice mixes as the rest, [`hear.py`](../hear.py) has a recognizer write down what it heard, and [`append_voices.py`](../append_voices.py) adds or replaces just those takes in the pack. Everything else in the pack stays byte for byte the same |
| Results | The workflow commits `sounds.snd` and [`heard.md`](heard.md) to the branch that ran. A line marked `!` in `heard.md` came out unclear: change its wording or its `pace` and run it again |

Voices are synthetic stock voices (Kokoro-82M, Apache-2.0), blended and shifted as in the [notice](../../../unity/SpaceDragon/StoryData/NOTICE.md). Nobody is recorded or copied. A line with no take yet is silent for 1.4 seconds in the game and its words still show when words are on.
