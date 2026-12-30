# The story's workshop

## Updating a family member

Unity scenes resolve the same [FamilyMember](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Family/FamilyMember.cs) by ID. Change motion timing there or in FamilyMotion. The chapter, cabin, clothed traversal and town actors share the fitted figure. A helmet-only view uses the same palette and keeps its own suit-only renderer. Do not use seat order to select a person.

To change an actor’s geometry or expression topology, use the original chapter models and suits as rig references and the [approved Tripo inputs](../../assets/game/characters/tripo-v1/PROVENANCE.json). Start from the checkout root with Python, NumPy, SciPy, Pillow and embreex 4.4.0.post1. Run the geometry and wardrobe steps only when changing their inputs.

```sh
python -B tools/story/tripo_cast.py
python -B tools/story/tripo_wardrobe.py
python -B tools/tripo/suit_fit.py --check
python -B tools/tripo/cabin-crew.py --all
python -B tools/tripo/cabin-crew.py --all --check
python -B -m unittest discover -s tests -p 'test_story*.py'
dotnet test tools/unity/chapter-tests/ChapterTests.csproj
```

For a new Blender suit export keep the five original `.suit` files together in a separate directory. Run `python -B tools/tripo/suit_fit.py --source path/to/originals` before packing, and pass the same source directory when checking. For the current five actors the script defaults to the original files in Git. It always measures from the original shell so repeated runs preserve the fit.

The packer reads this checkout’s StoryData. The SCC1 files hold the fitted actor and the HOM1 resources hold only clothes, collar and speech differences plus suit reveal timing. A stale wardrobe is rejected. The travel clip subset is copied verbatim from motion.sda for standalone Town Drive. The light streams track the same vertex order. The runtime poses and per-person gaze materials stay local to each performance. Use `--verify-kinship` only when reproducing the 29bf6206 source files.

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
