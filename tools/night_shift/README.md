# Asset night shift · cloud dry run

The receipts for the [first](../../docs/reports/2026-12-24-night-shift/README.md) and [second](../../docs/reports/2026-12-24-night-shift-two/README.md) batches have pictures, votes and measured counts. The [decision](../../docs/decisions/2026-12-24-assets-without-review.md) limits the entire workflow. No command here enables a scene, starts Unity, requests a new account, downloads a model, runs a generator, publishes or schedules anything.

## Run one brief

From the repository root, with Python 3.10+, NumPy and Pillow available, run

```sh
python tools/night_shift/shift.py job home.tv
```

This checks the actual glTF files against the [brief](briefs.json) and the provenance card, qualifies both readers and scores the blind ballots for the exact files and views. Each run writes an isolated result in ignored `artifacts/night-shift/`. Use `all` for a batch of the five offline checks. It does not apply five changes in a night.

To rebuild the geometry and the four matching Cycles views as well, install Blender locally or point `BLENDER` at the executable. The receipts use Blender 4.3.2 on Linux. The following command goes from procedural source to verdict without a running Editor.

```sh
python tools/night_shift/shift.py job home.tv --make build
```

- **CANDIDATE** means two independent readers preferred both the realism and the fit of the staged Blender art, with identity intact, in both orders. Unity import, gameplay, full-scene comparison and performance gates remain closed.
- **KEEP ORIGINAL** means the object, realism or fit lost, tied, or changed with presentation order. The attached reason is feedback for the next try.
- **HOLD** means missing, stale or invalid evidence. A changed source, scan, export, image, brief, exam or reader model cannot inherit a pass. Another platform may render different pixels. Supply fresh independent sessions for those images. There is no score override.

The cloud dry run accepts only a disabled manifest with all active versions zero. The three levels are standalone glTF 2.0 files with adjacent binary buffers and common maps. Keeping the levels separate permits direct inspection and shares the textures. Keep the files together. No GLB or editable Blender source binary is embedded in the game.

## Inputs and finishing

The allowlist comprises H02 desk and bookcase, H03 seating and television, three stock traffic cars, the Dogfight's enemy fighter, and the [street props](#street-props-the-ones-that-can-be-on). Protected targets fail before Blender starts. Do not add the family, real faces, dragon, layout, instructional or readable content, approved designs or gameplay mechanisms. The masters use original [procedural geometry](../../assets/source/night-shift/v1/) and existing CC0 scans where indicated on their cards. The television and monitor never carry live content. Unity retains the signal display, button, lights, colliders, navigation, rig and game state.

`--make find --scan <local-directory>` accepts a locally available static Poly Haven glTF in the [trial fetcher](../../docs/reports/2026-12-24-sofa-trial/fetch.py) format. Stage only verified free, nonprotected material. This reads the attribution, page, license, byte counts and SHA-256 of the source and each dependency. It does not authenticate an author's claim of ownership. Unsupported formats, external URIs and bad hashes fail closed. No network fallback. `--make generate` is a disabled socket with no provider or credential path.

The finisher works in metres and checks the incoming shape before allowing small normalization corrections. It grounds the center, bakes transforms, transfers fine cloth detail to texture maps, preserves discrete parts while simplifying, then opens all levels again in Blender. The separate reader checks packed arrays, actual triangles, winding, welded boundaries, loose vertices, support groups, dimensions, pivots, texture decoding, bindings, tier limits and material channels. The support check uses overlapping shell bounds with a 5 mm tolerance, including an exception for the wall-mounted TV. It cannot prove surface contact or absence of interpenetration. Only static triangle meshes are eligible.

## Adding a model

1. Add a brief to [briefs.json](briefs.json), with today's exact size. `report` names the batch's folder under `docs/reports`. `merge` joins the finished parts by material, so 172 parts reach the game as ten. `mounts` lists the spots where the game attaches something, such as a roof rack, and how high the model has to be there.
2. Add the slot to `ALLOWED` and `MASTERS` in [facts.py](facts.py), to [slots.json](../../assets/game/night-shift/slots.json), and to the size table in `Runtime/NightShift/NightShiftReview.cs`.
3. Write the builder in [the sources](../../assets/source/night-shift/v1/). [forge.py](../../assets/source/night-shift/v1/forge.py) unrolls closed parts, packs one sheet, and works out wear, dirt and fine relief on it. [fighter.py](../../assets/source/night-shift/v1/fighter.py) and [cars.py](../../assets/source/night-shift/v1/cars.py) show how. Rebuild today's version there too, and measure it against the game's file.
4. Give it a set and a camera in [studio.py](studio.py).
5. Run `shift.py job <slot> --make build`. It stops at HOLD, because nobody has voted. Copy the model and its four pictures into place. Look at all three distances, and from behind too, because the judges only see the front. Then hold the vote.

## Street props, the ones that can be on

The Town Drive's mailbox, bin, street light and two fences have [a list of their own](../../assets/game/night-shift/street.json). The eight models above stay off. A street prop that is on goes into the next Windows build, so it has to win its blind vote first.

```sh
python tools/night_shift/shift.py on street.pole
python tools/night_shift/shift.py undo street.pole
```

- `on` refuses a prop without a win. [test_street.py](test_street.py) checks the list again on every push: the model that is on must be the exact one that won.
- `on` also refuses a model that has since scored worse than the old shape in a real build ([judged.json](../screenshot_judge/judged.json)). The [screenshot judge](../screenshot_judge/README.md) switches such a prop off by itself after a cloud run. Newer pictures of the same model, or a changed model with a new vote, clear it.
- [TownDriveStreetPropsImport.cs](../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Editor/TownDriveStreetPropsImport.cs) brings in whatever is on when the Town Drive scene is set up. If a model won't import, the game draws today's shape and the build log says why.
- `SpaceDragon.exe -oldStreetProps` shows today's shapes for a comparison. Name some to change only those: `-oldStreetProps street.pole,street.bin`.
- `dotnet test tools/unity/street-props/tests/StreetPropsTests.csproj` runs the import and the placement on the real models, without Unity.

To add one, give its brief `"list": "street"` and add the slot to `STREET` in [facts.py](facts.py), to the list, and to `Known` in the Editor file.

## Blind readers

[ballots.py](ballots.py) holds a vote between two agent sessions that see only unlabeled pictures. It adds one pair that ought to lose: the right brief beside the wrong car. If a model changes after the vote, `ballots.py again` asks the same sessions afresh, and `close` refuses to count until they've answered.

`python tools/night_shift/exam.py artifacts/night-shift/exam` builds four reconstructions of dated choices and six controls. Keep answer keys and maker metadata outside reader context. The recorded run used two fresh, independent agent sessions, each seeing only anonymous briefs and pictures from [judge.py](judge.py). No human looked at these as a playtest. The saved ballots are normalized to a = original and b = candidate for objects, and a or b = the file stem for exam items. The first side map explains the left and right references in the reasons. The second round reverses the pictures and shuffles pair order. Both orders must be right for a point. Each reader needs 9/10 before seeing any job. An identity mismatch wins over better realism. A flip on any criterion discards that vote. A tie on realism or context retains the old model.

Use `--model` or `NIGHT_SHIFT_MODEL` to identify the actual reader version. The default refers to the recorded session cohort. A different version holds the job pending a new exam. For fresh work, `--reader codex` uses an already available Codex installation with the named model. This optional path sends only the synthetic previews and briefs for visual assessment. Use only within existing no-extra-cost access. No sign-in, fallback, generator or purchase flow is provided. It starts an ephemeral read-only assessment in an isolated directory for each presentation, two independent ballots per order. The model label is the requested CLI model. For a different host, `--reader <absolute-local-executable>` takes a local adapter. This path regenerates the exam and takes both ballots before asking the readers to assess the job. The adapter must isolate each opaque session from the maker and the other session, limit file access to the supplied images, and report its actual model identifier. The process is run without a shell in an anonymous packet folder. Each call receives JSON on stdin with `model`, `session`, `stage`, `round`, `rubric` and `pairs`. A pair maps an opaque token to a brief and L/R arrays of local JPEG names, neutral then contextual. Return one JSON object on stdout with matching model and session plus an answers object keyed by every token.

| Stage | Answer for each token |
| --- | --- |
| exam | L, R or tie |
| votes | [identity, realism, context, short visual reason]. Identity allows L, R, both or neither. Other choices allow L, R or tie. |

To repeat the deliberate failures, run

```sh
python tools/night_shift/test_shift.py -v
blender -b -t 2 --python-exit-code 1 -P tools/night_shift/negatives.py
```

The suite scores the real negative ballots and mutates disposable copies of the real exports. The second command regenerates the two rejected visual fixtures in ignored scratch space. No losing models are added to the catalog.

## Rollback

```sh
python tools/night_shift/shift.py undo home.sofa
python tools/night_shift/shift.py off
```

The first command restores just that slot's previous version. The second sets the global enabled flag to false and retains the per-slot selections. Both are no-ops on the shipped zero list. The future host must reapply the manifest or restore the current swap handle.

## Windows handoff

After prompt 1, create isolated visual children at the anchors in the brief. Do not disable any mixed furniture batch. Keep the room, interactable screen, live traffic emitters and vehicle rack independent. Prepare a static, identity-baked prefab with one LODGroup per slot, matching layer, three strictly decreasing levels, final transition at zero, and all renderer bounds in anchor space. Preserve material roles when batching. Test clearcoat, normal maps and emissive strength explicitly. A resolver should return only a verified prefab for the requested name and version. Call `NightShiftSlots.TryApply(json, name, anchor, originals, resolve, ref current)` with one handle per instance. Original direct child renderers are named `<slot>.v0`. On failure they stay visible. No scene calls this API yet.

Use the [Phase 0 runbook](../phase0/README.md) and [journey capture](../unity/run-town-journey.ps1) for matched player evidence. Compare unmodified player frames, scene memory, interaction, parking, signal and traffic braking before making any art active. Use the scene limit and nearest-rank p95 check in `shift.performance` with the actual Lenovo samples. The full-picture judge must see Windows captures. Scheduling, promotion, per-night retries and weekly cleanup belong to the Windows workflow.
