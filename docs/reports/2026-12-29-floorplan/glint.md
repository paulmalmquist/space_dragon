# The Hum · Eyes, hair and speech detail

December 30, 2026 · SD-194 · lenovo/seated over [Satin](satin.md) at 0d181642

## Inputs and scope

The owner renewed the request to continue photorealism with free assets. SEATED notified OSCAR and GRADE, recorded the reservation in ACTIVE-UNITY.md and guarded each player session with the shared mutex. Review uses the existing private copy of GRADE 423cd644, Unity 6000.6.7f1 Windows, AMD Radeon (TM) Graphics. Original build preserved. No shared Family, Dogfight or Town Drive edits. No uploads, purchases, package scripts or new family references.

Checked unity-cli.md and common-workflows.md. Unity CLI 1.4.0 reported current. Asset Library searches filtered to free covered realistic human iris, hair anisotropic and human teeth gums mouth.

| Candidate | Decision |
| --- | --- |
| [Eye Advanced](https://assetstore.unity.com/packages/3d/characters/eye-advanced-30762) | EyeAdvanced_2 is a separate 960-triangle prefab. The fitted family uses two curved patches and custom lid strips. Keep those fits and the blink and gaze tracks. Revisit a corneal shader in a dedicated URP review. |
| [MakeHuman system pack](https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html) | Used eyes/materials/brown_eye.png and brownlight_eye.png. CC0 per the accompanying material files. Source digests are checked by portrait_detail.py. The lighter map retains Paul's existing hazel palette. |
| [Sidekick Modular Characters](https://assetstore.unity.com/packages/slug/336970) | SK_HUMN_BASE_07_36TETH_HU01 is a 304-triangle low-poly model with 88 bones. Keep the fitted mouth strips. |
| Hair results | Search returned hairstyle meshes and a sprite. Keep current silhouettes and change the strand response in the existing lighting model. |

## What changed

StoryRig.Performance.cs binds three optional local maps when present. Old saves and the fallback texture paths are unchanged. The 512 × 160 iris maps use the existing 64 × 20 mm chart, retaining separate lid regions and the original gaze offset. A second trial lifted the brown iris after the first read as black on the children. Catchlights are painted into the map and follow the iris. They cannot respond independently to viewing angle. The shared 512 × 512 hair texture varies groups of strands at two scales and reduces the broad highlight. All RGB skin channels of PortraitWeave match the source. The three maps total 832,720 bytes on disk. GPU memory was not measured.

The rest pose blends a small amount of the closed-lip speech shape after a pause, fading with voice level, smile and deliberate jaw movement. The first review still showed bright dots between Paul's lips. The underlying HOM1 clothing data restores two mouth strips for speech. The bright strip samples a shared clothing atlas. A separate unfilmed candidate applies lip shadow on those head vertices to preserve the shirt. This candidate is excluded from Glint. The offline check reads the original restoration tables and independently identifies the lighter samples by color.

## Local checks

From sd-seated with the fitted resource folder in sd-floorplan and the two unmodified CC0 eye images locally renamed brown.png and brownlight.png, run the following PowerShell commands.

    $r = '../sd-floorplan/unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/Resources'
    python tools/story/portrait_detail.py artifacts/shoot/brown.png artifacts/shoot/brownlight.png "$r/PortraitWeave.png" artifacts/shoot/GlintDetail
     $env:PYTHONPATH = "tools/story"
    python artifacts/shoot/check_portrait_enamel.py "$r/TripoCrew" --rig artifacts/shoot/VeilRig.cs

PASS on two matching bakes and byte equality against the private player's three pages. Both outer lid strips matched their reserved colors. PASS on the exact restored sets for Paul 66, Maria 77, Luke 90, Luna 112 and Lyla 99. This checks the mask, not whether teeth look natural. The candidate uses the current atlas layout of the fitted source and must be rechecked if it changes.

## Player and delivery

The private runner retains the local motion, terrain and skin setup in the Satin receipt. Review-only automatic playback disables saving. The shipped GRADE player remains unchanged. Tested Story DLL SHA256 91f86398de6dd8b1add28d587352a9d96d624f34f905d564db94a5b5055defad. Commands relative to artifacts/shoot, with the build scripts run from the worktree root.

    python glintbuild.py
    python glintclose.py compile
    python glintclose.py run
    python glintlyla.py compile
    python glintlyla.py run
    python glintrecord.py full Glint --width 1280
    python glintfilm.py
    python glintportraits.py
    python glintportraits.py 0.65
    python glintfit.py
    node checkglint.cjs

PASS for the continuous chapter with the same Film markers as Satin, through end-full at 21001. All five skin loads logged. The automatic route includes the previous missed-yard and missed-town-selected choices. The largest glove vertex change was zero across the 27 sampled Paul and Lyla poses. Matched room, yard, flight and final exterior frames were reviewed. Eye detail reads most clearly in the separate detail camera. Broad hair bands are softer but remain visible. The mouth can still show a bright sliver.

Local delivery under Downloads/The Hum - Glint. The-Hum.mp4 is 21,002 frames at 1280 × 720, fixed 60 Hz, stereo, 350.033 seconds. SHA256 ea4aace30221473cc1cd0838cd67ab88a53255cb5e7439cce7e8146b7738e2df. Remux preserved the compressed video and audio hashes. Chapter-1.html and Compare.html passed all eleven scene jumps in Edge with layout checks at 390 and 1300 pixels. Compare requires the adjacent Satin folder. Portraits.mp4 compares four performers over 12.5 seconds. Close-ups.mp4 includes all five over 15 seconds. Confirmed label rendering despite a fontconfig warning.

The offline player took 427.16 seconds including startup and recording. This is not a live frame-rate measurement. Released to OSCAR at 12:29:43 for the owner's microphone test. No further player launches. Live timings, manual play, Editor rebuild, EditMode and other devices NOT TESTED. The extra mouth shadow candidate in artifacts/shoot/VeilRig.cs compiled separately. Keep it out of the main change until a matched speech and pause test confirms it preserves tooth visibility during speech. No release or likeness approval.
