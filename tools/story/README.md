# The story's workshop

For the current [HOMECOMING](../../docs/reports/2026-12-29-floorplan/homecoming.md) cast, keep the original chapter models and suits as rig and clothing references. From the checkout root, run `python -B tools/story/tripo_cast.py`, then `python -B tools/story/tripo_wardrobe.py`, then `python -B tests/test_story_tripo.py`. These steps read the project’s [existing Tripo exports](../../assets/game/characters/tripo-v1/PROVENANCE.json), NumPy, SciPy and Pillow. They rebuild only the `tripo_*` chapter files. Regenerate the wardrobe after changing a skin or any expression topology. For a geometry-only change, `--wear-only` skips reprocessing the materials.

The Blender room source now places the smaller TV at the yard corner. To see the bedroom, sliding door, lining and working TV, run The Hum in the player. The standalone Blender and `-storyShots` views omit chapter-built details.

Makes every file in `unity/SpaceDragon/StoryData` for [chapter one](../../docs/engineering/THE_HUM.md). Runs on Linux with no Unity. [Sources and licenses](../../unity/SpaceDragon/StoryData/NOTICE.md).

The scripts expect one working folder, `/home/claude/story`, with `tools`, `cfg`, `work` and `out` inside. To use another, change that path in the scripts first. They also need Blender 4.3 as `blender`, and Python with `numpy`, `opencv-python`, `pillow`, `scipy`, `xatlas`, `soundfile`, `soxr`, `kokoro-onnx`, `pyworld` and `cairocffi`.

| Step | Command | Makes |
| --- | --- | --- |
| Scanned things | `python3 fetch.py <kind> <size> <names>` | Free models and surfaces from Poly Haven |
| People | `blender -b -P avatar.py -- cfg/luke.json out` | A body with its face shapes. Same for `paul`, `maria` and `luna` |
| Clothes and skin | `python3 skins.py` | Pajamas, sweater, shirt and faces |
| Motion | `blender -b -P clips.py`, then `python3 pick_motion.py` | Recordings, trimmed to the ones the scenes use |
| Suits | `python3 suit.py` | Five suits that grow from one point each |
| Rooms | `bakeall.sh`, then `python3 compose.py cfg/room.json 1.05` and `cfg/yard.json 1.0` | The living room and yard with their light painted in. About 25 minutes |
| Lawn | `python3 grass.py 62000` | Blades that take their color from the ground under them |
| Loose things | `blender -b -P props.py` | The pod, fence panel, limbs and blanket |
| Town | `STORY_HOME=<lat,lon> python3 town.py`, then `mapdat.py` | The town at night, and the map made of light |
| Sky | `python3 sky.py` | Stars and the moon |
| Dragon | `blender -b -P dragon.py` | The hologram |
| Flat pictures | `blender -b -P rocket.py`, then `python3 pictures.py` | Title, button pictures, the launch, the signal, blocks and cards |
| Voices | `python3 voices.py`, then `python3 hear.py` | Every line in `cfg/lines.json`. `hear.py` has a speech recognizer write down what it hears, to catch lines that don't come out clearly |
| Sound | `python3 sounds.py`, `python3 music.py`, then `python3 pack_sounds.py` | One packed file, with mouth shapes |

`python3 check_motion.py` lists any recording that jumps, or that doesn't meet itself when it loops.

**The map's center stays out of the repository.** `STORY_HOME` is the family's address as two numbers. Give it on the command line. Don't save it in a file here.
