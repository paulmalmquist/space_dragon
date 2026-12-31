# SD-200 · Private portrait fitting and viewer

December 31, 2026 · art/people-first above 2f273dfa · [Direction](../../decisions/2026-12-30-people-first.md) · [Prior study](people-first.md)

## Refined portraits

December 31, 2026 · art/people-first above 58d9d458 · IMPLEMENTED and locally VERIFIED · Owner review OPEN · HOLD for game work and release.

Use **Space Dragon Family 3D** on the desktop. Choose Everyday or Suit. Choose **Close-up** to center the eyes and smile. **See previous** loads the preceding fitted model using the same view preset, while **See latest** returns to the new model. Each revision saves a separate decision against the GLB hash. Keep the private archive and all review material outside Git.

### Tripo and local changes

Checked five original assets and their corresponding rigs in Tripo Studio against the existing asset provenance. Used the existing source geometry and sampled the corresponding Tripo normal and roughness maps through the pre-fit UV coordinates. Wrote the resulting surface variation into new skin normals and colors. Both girls use the same source face. No new generation, credit spend, remote upload of photos or sharing of likenesses occurred. The rig records establish the base lineage only. The review files contain fixed poses.

The new models use individual tapered hair ribbons, brows and lashes, a physically scaled pore normal texture, a separate iris texture and a curved reflective layer within the lids. Smile depth follows the individual lip contours, corners and tooth gaps. The ear repair uses the opposite ear from the same head, with matching skin coloring to avoid a cloth-colored patch across the seam. The outer hair mass, tooth outlines, side views and skin lighting remain approximate. The suit seals and hair differ locally around the neck. The light suit palette remains undecided.

### Checks

| Scope | Evidence |
| --- | --- |
| Local files | The ten GLBs under Refined contain 646,533 to 727,078 triangles each, including 12,918 to 16,290 scalp strands. The preceding ten under Portraits retain their archived hashes. The earlier viewer metadata and stills are in Archive/Portraits-58d9d458. |
| Format | The Khronos validator returned zero errors and zero warnings for all 20 GLBs. Decoded viewer bytes match each standalone file. The private Checks.json SHA-256 is `37bffe77e9551a8da5cc195c84ba23769a137a331c949460064d47a1e9172d4d`. The private register SHA-256 is `e4d2948e6a40696e36a43b083abc36766164ea725913d95d5e8ee5e563949fbf`. Informational empty nodes remain from retired eye patches. |
| Geometry | Measured zero open and zero over-connected edges within the defined front face region of each revised head after welding equal positions. All five pairs match within 0.0001 mm on the corneal, brow and lash positions. The common central face passes position and color comparison in both girls’ outfits. Comparing all head vertices also includes the different neck and hair fits, so entire heads have different counts. This check makes no claim about garment or hair watertightness. |
| Viewer | Edge with software WebGL on Windows. Exercised drag, wheel zoom, Close-up, Side light, outfit changes, previous model, model download checksum and isolated note save and export. Corrected an ear color seam after the first inspection. Rechecked the four affected ear surfaces, all GLBs and their corresponding browser model data. |
| Remaining limits | Visual inspection only. Static smiles and high-density geometry. No facial rigging, animation, video, Unity build, hardware timing, mobile device run, publishing or game approval. Owner acceptance of each appearance remains open. |

For this revision, set `SD_TRIPO_TEXTURES` to the existing private Tripo textures directory. `SD_PORTRAIT_DETAIL` defaults to the local VeilDetail folder under artifacts/shoot. It must contain the project’s hair_weave.png pore field. Use the commands below with the same private recipe and labels. Keep the original Portraits folder beside Refined for comparison.

## Previous portrait pass

### Scope

Owner requested more human features using the new references, the same face for both girls with pigtails as the distinction, and a working 3D viewer. The existing text-generated Tripo heads and clothing provide the fitted bases. Keep all images, landmarks, private recipes, derived models, inspection renders and decisions off Git. No new Tripo jobs, external likeness services or Unity imports.

The primary facial samples were taken from four individually selected regions in photos 3, 4 and 5. Use photo numbers and hairstyles as review titles. They identify a reference region, without assigning a name across photographs. The model names in the tools identify pre-existing wardrobe slots only. The ponytail and pigtail variants use the same expression and cranial basis. The second outfit uses the same pajama cut with a lavender tint to avoid floating locks and neck gaps from the former body. Its light suit color remains open.

### Inspection and rollback

Open **Space Dragon Family 3D** on the Windows desktop. This shortcut targets the Edge executable in app mode with the local file URI. It does not change file associations. The optional link uses a private 127.0.0.1 loopback helper and a random per-session path. The helper serves only the review page and its 22 script files. The reference pictures, directories, archive and review notes are outside its allowlist. Stop it with the portal script's Stop action. The desktop shortcut is independent of the helper. Notes belong to the chosen browser origin and file hash. Export before switching origins.

See previous loads the prior grooming study. Archive/Previous-2f273dfa preserves its viewer metadata and lineup. Source files under Everyday, Suits and Studies are unchanged. File hashes and approval decisions remain separate. All ten new models are **HOLD**.

### Evidence

| Check | Result |
| --- | --- |
| New surface | Refit a dense vertex-colored surface with locally estimated depth, eyelid relief, an independently shaded eye surface and interpolated skin samples. The face can be inspected in profile. Source frames and background textures are excluded. Existing clothing, hair clumps and body structure limit fidelity. |
| Format | PASS. Khronos glTF validator reported zero errors and warnings across ten portraits and ten prior studies. Checked the viewer bytes against every GLB. Private Checks.json SHA-256 is `06dccc9953adb8cfe063ee1c49e67137277147c9df6311df30fc3b99ef9b00a9`. |
| Mesh | PASS. All ten new front facial regions had zero open or over-connected edges. The facial region check welds duplicate positions across material boundaries. It covers facial edges only. It does not establish watertight hair, clothing or hands. |
| Viewer | Desktop Edge and headless Edge with WebGL software rendering. Tested 1280 × 846 and 390 × 844 CSS pixels, face, hands, body, clothing choices and previous version. A separate isolated profile exercised note storage and export. Browser tests measured changes in viewport pixels after an actual drag and wheel input, downloaded and verified the selected model, and checked the private link. No edits to owner notes. |
| Limitations | Static smile only. Skin retains some directional lighting, and the head profiles, hairlines and tooth detail are approximate. The profiles use a single viewpoint per fit. These high-density meshes are for local inspection only. No approval, speech, facial rig, gameplay, capture, Unity run, live performance rating or mobile-device verification. |

## Tools

The tools under tools/asset-review work with the private review root. Use Python 3.11 with MediaPipe 0.10.21 for offline control points and NumPy, Pillow and SciPy for geometry. Supply the dedicated local recipe separately, with one reference path, points path and display label per wardrobe slot. Each label in the viewer labels file matches the corresponding recipe label. Never store these inputs in the repo.

```text
python -B tools/asset-review/measure.py <input> <points.npy> <left> <top> <right> <bottom>
python -B tools/asset-review/fit.py <review-root> <private-recipe>
python -B tools/asset-review/check_portraits.py <review-root> <labels>
python -B tools/asset-review/prepare.py <review-root> --labels <labels> --modules <node_modules>
pwsh -NoProfile -File tools/asset-review/Family-Portal.ps1 -Action Install
```

The exact next decision is the owner's visual assessment of naturalness, facial resemblance and each outfit. Preserve the hold on gameplay and films.
