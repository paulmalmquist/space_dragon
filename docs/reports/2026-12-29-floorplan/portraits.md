# SD-200 · Private portrait fitting and viewer

December 31, 2026 · art/people-first above 2f273dfa · [Direction](../../decisions/2026-12-30-people-first.md) · [Prior study](people-first.md)

## Child walking study

December 31, 2026 · SD-200 · art/people-first above 830a2879 · IMPLEMENTED and technically VERIFIED for private Blender review. Owner review OPEN. No release approval.

**Inputs and limits.** Six originals in a separate local archive matched their source SHA-256 digests. The owner supplied the label for the batch. The private index records file order and views. No photograph entered the modeling scripts, repository, Blender files or viewer package. The original reference inventory stays unchanged. The adult source still matches the SHA-256 from its receipt. The first handoff contained stills only. No Unity work, external generation, upload or deployment.

**Build.** Use Blender 5.2.1 LTS in a fresh background process with factory startup, offline mode and autoexec disabled. Run junior_study.py with the adult Stride.blend, the [same two-stride capture](#captured-walk) as take.json and a new local folder. It fits new clothes and hair, reshapes the rest mesh and joints, solves foot contact again, and writes Junior.blend for Cycles and Walk.blend for steering. Use walk_keys.py with Walk.blend. Open Junior.blend with junior_stills.py and pass a new stills directory. Run check_junior.py with Junior.blend and a JSON report path. Source and review outputs stay local.

**Scale and fit.** Metres, +Z up, −Y forward, uniform rig scale 0.626 after changing rest proportions. The sole-to-crown estimate is 1.107 m excluding hair. The height and sneakers are provisional. Reopened Junior.blend measured 41,041,421 bytes, 236 bones, 13 visible character meshes with 206,330 evaluated viewport triangles combined, 37 mesh materials, 81,652 scalp strands and 43 local Daz image dependencies. Clothing uses an underlying skin mask and deformation weights. Hair follows the head. The slight smile is fixed. Neither cloth nor hair is simulated.

**Matched stills.** The first pass (local backup 7e043f17) had dim eyes and a sharp jaw. The second (4d9a8fe5593b3b05601a575698d1841e09e8e46e5e8ce3e83742cd2dcddb8618) softens the jaw and lights the cornea separately. The eyes catch light and the lower face is fuller. The crown parting and slight smile are still stylized. Six views at identical poses and framing in Cycles at 720 × 900 and 14 samples took 75.77 and 81.11 seconds respectively from opening to the last still, with concurrent checks. These times do not measure game performance or isolate the cost of lighting. The steering preview was inspected separately in Workbench at 640 × 800.

**Motion.** The [CMU adult take](#captured-walk) was adapted for 0.372 m nominal steps and 139 steps per minute. Checked all 186 frames at 36 fps, 4.446 m of root travel, 12 landings and 74 consecutive flat-contact pairs. Maximum measured flat tread displacement was 0.0022 mm. The lowest shoe was within 0.094 mm of the floor. The left and right wrists moved 267 and 279 mm fore and aft relative to the hip. Pose sampling took 3.09 seconds offline. Zero detected cardigan/leggings or hand/torso garment intersections across the 62 distinct poses. This check excludes sleeve seams and the interactive start, turn and stop blends.

**Review.** Downloads / Space Dragon Asset Review / Walk / Junior contains the two scenes, six stills, metrics, a launcher and controls. Reopened both files. Compared front and side views during fitting. Tested W, A, camera switch, reset, Escape and restoration of both actions through native Blender events. The steering preview simplifies the strands and eye surfaces. Review proportions and motion separately from facial resemblance. The existing production hold continues. Real-time performance, phone, game export and runtime integration are NOT TESTED.

**Private clip on request.** December 31, 2026 · SD-200 · art/people-first above 5b78f08b. Rendered the unchanged Junior.blend using walk_render.py with the scene, its parent and a fresh private frame folder as arguments. The camera tracks from front to side. Cycles CPU rendered all 186 frames at three samples with denoising in about 561 seconds. FFmpeg encoded a silent H.264 MP4 with fast start, 576 × 720 at 36 fps for 5.167 seconds. The local file Lyla-walk.mp4 beside the model is 2,537,171 bytes, SHA-256 e246c79a9c98a93b8bddf659a6b13edd385deb7683b8a6a3eeafc7df393c3701. Verified 186 unique source PNGs, decoded every output frame and compared each to the corresponding render. Reviewed frames 1, 74, 143 and 186 from the MP4. Camera projections at every pose left at least 24 pixels beneath the shoes. Hair follows the head rigidly and the facial expression stays fixed. Phone playback NOT TESTED. Owner visual review remains OPEN.

## Second walk

December 31, 2026 · SD-200 · art/people-first above 3cd7bb9b · [Owner request](../../../ideas/INBOX.md#december-31-2026--sd-200--child-walking-study) · IMPLEMENTED for private review. Owner assessment OPEN. No release approval.

**Reproduce.** In the same offline Blender 5.2.1 setup run `tools/asset-review/junior_motion.py` with the original Junior.blend and a new path ending in Junior.blend after `--`. The original SHA-256 starts with 4d9a8fe5. The second scene in the local Second walk folder is 41,107,528 bytes, SHA-256 15ddd4bd07a25abf19b83bbebef074c7056b6b6ee95b24d1f715023b5e21b19c. Use walk_render.py with a fresh frame folder as above. Keep Walk.blend for the unchanged steering preview.

**Animation.** junior_arms.py smooths rotations over the repeating two strides and lets the hands trail by about half a frame. junior_glance.py moves the eyes before the neck and head, with matching lid, lash and tear motions. junior_swing.py uses acceleration of the violet tie and a damped pendulum to bend the hanging strands. The ends lag behind the bend and lift slightly over the shoulder during turns. The smile, outfit, walk timing, lighting and camera setup are inherited.

**Verification.** check_junior.py on the revised file and check_junior_motion.py on both files passed. The 186 poses retained the original camera transform, hip and feet. The same contact test measured 12 landings with 0.0022 mm maximum flat tread drift. No hand or garment overlaps in the original test or the separate half-frame hand check. A projection check left at least 24 pixels beneath the shoes and 33 above the hair.

| Check | First walk | Second walk |
| --- | --- | --- |
| Hip-relative wrist motion, RMS third difference over 62 frames (left / right, mm per frame cubed) | 3.395 / 3.390 | 1.568 / 1.688 |
| Forward and back wrist range (left / right, mm) | 267 / 279 | 254 / 266 |
| Eye motion | Fixed | Three glances. Full closure at 40–41 and 107–108 |
| Mean ponytail tip travel relative to the head (side / fore-aft / vertical, mm) | Rigid | 40.6 / 33.1 / 33.2 |

**Hair clearance.** Checked all 186 poses and repeated the 50 affected poses after lifting the ends clear of the shoulder. The control segments cleared the neck and cardigan. The 9,750 loose strands kept their roots fixed and the remaining 71,902 strands retained their shape. Subframe hair contact and hair-to-hair collision were not tested.

**Video VERIFIED locally.** Lyla-walk-2.mp4, 2,529,226 bytes, SHA-256 51e53a897bfd8401d573d07e05f875a83b29f1415d72deb7605a0d4100fa0ca9. The first video and source still match their original digests. FFmpeg 9.0.1 encoded 186 unique renders as a silent fast-start H.264 file at 576 × 720, 36 fps, 5.167 s. Decoded and compared every frame to its render, with a worst frame mean absolute RGB difference of 2.21 levels or less out of 255. Inspected decoded frames 22, 40, 107, 129, 162 and 186. Both blinks read at full-body scale. The swing is clearest in profile and the hair tips look soft. Phone playback and runtime use NOT TESTED.

**Offline render timing.** Matched 186-frame route at full output scale, Cycles CPU on Ryzen 7 5825U with 14 threads, three samples and denoising. Intervals use the render log save times and the measured first frame, including warmup. Some checks ran concurrently. These numbers cannot isolate the cost of the animation.

| Take | Seconds | Median / p95 / p99 ms | Slowest 1% mean / worst ms | Over 33 ms | First frame ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Original | 561.41 | 2954 / 3235 / 3905 | 4792 / 5600 | 186 | 5600 |
| Revised | 650.74 | 3281 / 4266 / 4578 | 5174 / 5328 | 186 | 5020 |

## Camera smile

December 31, 2026 · SD-200 · art/people-first above 66036afb · [Owner request](../../../ideas/INBOX.md#december-31-2026--sd-200--child-walking-study) · IMPLEMENTED locally. Owner assessment OPEN.

**Reproduce.** In a fresh offline Blender 5.2.1 process, run `tools/asset-review/junior_smile.py` with the second Junior.blend and a new destination named Junior.blend after `--`. The Third walk file is 41,392,927 bytes, SHA-256 056d30cf700e7436c5f9889d772fc06adb64129257ac322798d03e57c4e4fc9c. Use walk_render.py with this source, its parent and a new frame folder. The earlier scenes, steering preview and videos remain separate.

**Expression and framing.** The previous face held a smile throughout. A fixed correction relaxes the corners and dimples. The animated mouth and cheeks start from this neutral shape. The eyes turn first. The smile rises after frame 14, peaks at 30–39 and relaxes by 65. The cheeks settle at 69. The first glance angles down toward the lens. A smaller reflection keeps the pupils visible. The lens starts close and widens from frames 48 to 112 along the existing camera path.

**Reopened scene checks.** check_junior.py passed with 12 landings, 74 flat-contact pairs, 0.0022 mm maximum flat tread drift and no overlaps in its garment test. Scale, bone count, mesh and material counts, strand count and local file dependencies match the previous study. Comparing the saved scenes across 186 poses showed identical camera transforms, 234 non-eye bone matrices, lid controls and evaluated points of all 9,750 loose strands. Only the two eyes rotated differently, within frames 11–42. The smile and cheek weights return to zero. Checked 3,682 lower-face triangles at 286 quarter-frame samples of the expression in rest space. None flipped. Both blinks retained their original timing.

**Clip VERIFIED locally.** Lyla-walk-3.mp4, 2,105,265 bytes, SHA-256 dc4f6643eab3bcaa8d6f0932292f8d158e9527593aae0faccb03a8cf3702b1f2. FFmpeg encoded 186 unique PNGs as silent fast-start H.264 at 576 × 720 and 36 fps for 5.167 seconds. All frames decoded. Largest mean absolute RGB error against the matching render was below 2.16 levels out of 255. Reviewed decoded frames 1, 19, 34, 51, 69, 113 and 186. The smile reads in close-up and has cleared before the side view. Hair remains soft in the wide shot. Phone playback and runtime integration NOT TESTED.

**Timing.** Same CPU, route, resolution, frame interval method and thread count as the second walk. The tighter framing and five Cycles samples through frame 80, then three, change the workload. Concurrent checks ran during the opening. Total 756.15 s, median / p95 / p99 of 3399 / 5695 / 6252 ms, slowest 1% mean 6512 ms, first and worst 6760 ms. All 186 intervals exceeded 33 ms in this offline render.

## Next character reference

December 31, 2026 · SD-200 · [Luke references](../../../ideas/INBOX.md#december-31-2026--sd-200--luke-references) · VERIFIED intake. All six JPEGs decoded and matched the owner's attachments byte for byte and by SHA-256. The private index preserves the supplied order, owner label and views. Use the neutral front for the starting shape, the smile for expression and the side and rear views for silhouette. No change to the 18-photo repository inventory. The originals and index stay outside the repository and review package. The initial intake requested references only. The [subsequent walk request](#luke-walk) covers local animation.

## Luke walk

December 31, 2026 · SD-200 · art/people-first above f170012a · [Owner request](../../../ideas/INBOX.md#december-31-2026--sd-200--luke-walk) · IMPLEMENTED locally. Owner assessment OPEN.

**Reproduce.** Open a clean offline Blender 5.2.1 background process with automatic scripts disabled. Run `tools/asset-review/luke_study.py` with the [third walk](#camera-smile) Junior.blend and a new Luke.blend path after `--`. The saved file is 24,192,144 bytes, SHA-256 7c73b1014d905aebe1b2b23715c1857a0825f3ac556df81f4f6343885486d23b. Run `walk_render.py` with that source, its parent and a new frame folder. The other scenes, launchers and videos stay in their own folders. The previous Junior.blend hash still matches.

**What to compare.** The two front views guide the neutral face and smile, with the other views guiding the hairline, ears and profile. The new fit narrows the jaw, lengthens the lower face, reshapes the nose and changes the brows and irises. The smile draws the lip corners outward, parts the lips over the fitted upper teeth and lowers the jaw. The lower lids lift with the cheeks and yield to the blinks. `luke_hair.py` builds a short cut and `luke_clothes.py` builds a navy plaid crewneck and indigo trousers. The print is simplified. Height, shoes and the adapted adult motion are working choices. No new scan or child motion capture.

**Geometry.** In the reopened file, checked 3,617 lower-face triangles against their relaxed normals at 286 quarter-frame samples. No reversals. Triangle areas stayed between 0.41 and 2.10 times the resting areas. This test covers the fitted expression in rest space. The camera lens eases from 170.8 to 56 mm.

**Reopened scene VERIFIED.** Compared all 186 frames with the third Junior walk. No differences in camera transforms and lens, route, wrist and foot transforms, shoe vertices, head and eye rotations, blink curves or original smile weights. The jaw follows the new smile. It peaks at frames 30–39, then eases to zero by 65. The cheeks settle at 69. The added lid motion yields completely to the two full blinks at 40–41 and 107–108. All 236 bones are retained. Measured height in shoes excluding hair was 1.107 m. The 4.446 m route has 12 landings and 74 flat-contact frame pairs with maximum drift below 0.0022 mm.

**Fit and privacy.** Checked hands against shirt and trousers, shirt against trousers and sleeves against trousers through all 62 poses in a stride cycle. No intersections in those tests. Maximum garment weight sum error below 0.000001. The 121,612 hair curves follow the head. The same 43 local Daz images are present. No packed images or reference boards. All six archive hashes matched the private index. No photo supplied to the render.

**Clip VERIFIED locally.** Luke-walk.mp4, 2,395,233 bytes, SHA-256 42063c9fd39c050ada3798b9d3cec8758f55b65582580b71b5cc37fbc4fa7ab1. Encoded 186 distinct PNGs in order at 36 fps using FFmpeg, libx264 CRF 15, BT.709, 4:2:0 and fast start. Silent 576 × 720 video, 5.167 seconds. All 186 frames decoded. Worst frame mean absolute RGB error against the matching render was below 2.51 levels out of 255. Verified the delivered copy by hash and decoded it again. Reviewed frames 1, 19, 34, 51, 69, 113 and 186 of the MP4. The smile shows before the pullback and releases as he turns. The short fringe is soft and a few small areas of scalp show between strands. Owner likeness and costume review OPEN. Phone, Unity and interactive playback NOT TESTED for this take. Private review only. Nothing approved for release or uploaded.

**Timing.** Same 186-frame route, resolution, camera, denoising, five samples through frame 80 then three and save-interval measurement as the third Junior take. Blender Cycles CPU on Ryzen 7 5825U, 14 threads. The 598.27 s run had median / p95 / p99 of 2774 / 4632 / 5275 ms, slowest 1% mean 6370 ms, first and worst 6880 ms. All 186 intervals exceeded 33 ms. Concurrent checks overlapped the opening. The previous 756.15 s render used other clothes and longer animated hair. These offline timings cannot predict player performance.

## Captured walk

December 31, 2026 · SD-200 · art/people-first above a0bff2d1 · IMPLEMENTED for local review. Owner assessment OPEN. The [first take](#walking-test) and launchers remain intact.

**Review.** Downloads / Space Dragon Asset Review / Walk / Mocap contains Stride.mp4 and the Walk with motion capture shortcut. Start with the front view, check the hands passing the outer seam and use the last two seconds for the side view. The same clothed stock adult crosses 6.41 m of the previous courtyard in a straight line. No family media, Unity changes, builds, paid content, account access or uploads.

**Source.** The [CMU Graphics Lab database](https://mocap.cs.cmu.edu/) supplied subject 08, trial 03, via [Bruce Hahne's MotionBuilder BVH conversion](https://github.com/una-dinosauria/cmu-mocap/tree/master/data/008). Readme credit follows. The data used in this project was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217. File SHA-256 is 341df8c3b8d99976e8fe320ddc3e1cd764f55ecac3165e69df07ef0e439b5ca5. Compared 02_01, 07_01, 08_03 and 35_01. The 08_03 wrist arcs were fuller and well balanced. No ActorCore file was used.

**Fit.** Discard the T pose, sample world joints at 120 Hz, remove drift, crossfade two captured strides and fit 62 poses to the 236-bone figure. Preserve shoulder motion and delayed elbows and wrists. Rebuild contact using actual sneaker geometry and toe weights. Smooth both knees and the pelvis with a periodic least-squares fit while keeping planted shoes fixed. Alter the leg openings, side seam, cloth cross sections and weight transition under the shirt. First measurements showed eight hand overlaps up to 13.18 mm. Adjust the backward arm path for the clearance check below. The reopened scene passed 62 poses at render subdivision with zero measured hand, shirt or exposed-leg intersections against the shorts and no measured hand intersections against the shirt. The narrowest sampled lateral hand clearance against the shorts was 3.02 mm.

**Local checks.** Run check_stride.py on both Cycles scenes. Reopened and measured all 156 and 155 poses. Count the first strike below 0.5 mm after a swing above 10 mm to separate real steps from low rebounds. Over 12 old and 10 new landings, the largest measured angular speed of the knee across three adjacent intervals fell from 434 to 122 degrees per second. At least 26 of 54 tread vertices within 0.4 mm of the deck in successive frames defines flat contact. The largest horizontal displacement of any tread vertex in those pairs fell from 1.483 mm to 0.003 mm. The new left and right wrists travel 422 and 441 mm relative to the hip along the walking axis. Pose evaluation took 11.40 and 11.23 seconds under CPU contention. These are offline observations on different paths and sample rates, with no live frame-time or visual approval claim.

**Film.** Stride.mp4 is a silent 576 × 720, 30 fps H.264 with 155/155 decoded frames in 5.167 s. SHA-256 is c307fc23611174e062dca675daf644a6fb8ae14fa80c15844bb2fc8108b99dd6. Cycles CPU rendered the sequence at three samples in 446.5 seconds with other checks running. The prior study took about 512 seconds with four samples. This is not a controlled speed comparison. Reviewed frontal, oblique and side stills from the encoded file.

**Scope.** The two repeating strides cover steady walking. The interactive viewer blends rest and steers separately, so turning can slide. Facial expression is fixed. Check clips at normal speed. Blender's simulated W, A, C, R and Esc events passed in an isolated window. Phone hardware and manual input are untested. The earlier game hold remains in force.

**Reproduction.** Use Python with SciPy to run walk_capture.py with 08_03.bvh and a fresh take.json. In Blender 5.2.1 background mode with factory startup, offline mode and automatic scripts disabled, run walk_retarget.py on the prior Courtyard.blend, take.json and a new scene path. Run walk_render.py with that path, a new review directory and a fresh frame directory. Render and encode at 30 fps, H.264 yuv420p with fast start. Use walk_preview.py with Walk.blend, a new PNG and the saved Stride.blend. Run check_garments.py on Stride.blend, a fresh CSV, 62 and 1. Keep inputs and all resulting binary files private.

## Walking test

December 31, 2026 · SD-200 · [Specific exception](../../decisions/2026-12-30-people-first.md) · IMPLEMENTED and locally checked. Owner review OPEN.

The local review folder is Downloads / Space Dragon Asset Review / Walk. Use the Windows shortcut for keyboard control. The generic Ty adult follows a 6.92 m courtyard route in the clip. The character remains separate from the family, from Unity and from Town Drive. No purchase, upload or publication. This is a private Blender study.

- The front and side controls exposed a break in the earlier shorts and different skin tones at distance. The first shorts test targeted a non-deforming thigh bone. Track shorts now follow the deforming thigh twist bones. The tee, new shorts, socks and shoes were checked in new stride frames. The body material originally covered the torso only. Head, torso, arms and legs now have the same shader graph with four separate maps per region. Hands use a relaxed finger curl. The eyes retain a fixed expression.
- Animation uses the existing MIT Microsoft Rocketbox walk in public/assets/drive/pedestrians/adult-male.glb, SHA-256 starting 12929a45957d. Its skeleton supplies timing, weight change and arm trajectories. The target uses a 236-bone rig with hair attached to the head, two-segment knee placement, rolling toes and ground correction. Motion capture origin is unverified. Preserve the accompanying license. Unity Timeline's installed GameplaySequenceDemo includes Turns_StartStop-Wk, Nav-Turn_on_Spot and Nav-Accelerations for later evaluation. Those clips are untested on Ty.
- Courtyard.blend supplied 156 consecutive 576 × 720 frames at 24 fps. Rendered offline in Cycles with four samples per frame on the laptop CPU in about 512 seconds. The result is a silent 6.5 s H.264 clip, fully decoded, SHA-256 b638c9f400df00ad66223ec26c4f9cdea040975cdac3f5ec89dd3ef9802f6c49. This is offline timing only. Walk.blend adds viewport colors and simpler eye shading. It uses the same keyframes. The court contains 36,891 triangles and the pair of shoes adds 11,476. The live viewer uses a simplified lighting model.
- All 156 poses tested. The bottom of the lower shoe remained 0.025–0.131 mm above the deck. The initial fixed 0.15 mm expectation missed the rig's 0.966833 world scale. Recomputed world positions from the independent correction log and checked penetration separately. The largest forward or lateral sole drift in 71 flat-foot frame pairs was 1.48 mm. Interactive steering scales the step distance with the rig. Direction changes while steering can still slide. The pose tests on the Ryzen 7 5825U under simultaneous capture took 6.59 s and exclude display cost.
- Reopened Walk.blend and tested the 1.12 m interactive stride, turn, pause on focus loss, camera cycle, reset and route restoration. A separate offline Blender 5.2.1 window using its native simulated event queue passed W, A, C, R and Esc. No manual keyboard rating, phone hardware test, Unity player measurement, published asset or character approval. The arms can look stiff, the clothing is skinned and the eyes do not blink. Realism at conversation distance remains open.

### Local reproduction

Use new destinations. In tools/asset-review, genesis_eyes.py takes the Genesis 9 study folder, a fresh Eyes.png destination, refract and full. Run walk_motion.py with the local adult-male.glb and an empty working directory's cadence.json output. Use walk_studio.py with Eyes.blend, that working directory and route in an offline Blender session. This generates Courtyard.blend and ground.csv. Render frames 1–156 using the saved settings. Encode as H.264 yuv420p at 24 fps. Run walk_preview.py with a fresh Walk.blend, a test PNG and the Courtyard.blend directory. Keep ground.csv alongside Walk.blend. Run check_walk.py with Walk.blend and a JSON receipt destination. To steer, launch Blender with --factory-startup --offline-mode --disable-autoexec followed by Walk.blend and -P walk_keys.py. The shader maps and all model and image outputs stay local.

## Daz and Blender

[See the separate walking review](#walking-test) for the latest exception and the arm and leg material correction.

**December 31 eye comparison.** The original Ty lid skin was present above misaligned attachments. The initial mean vertical offsets across 32 points per side were 3.143 and 3.137 mm. In genesis_eyes.py, the refract variant fits both optical surfaces and the tear and lash boundaries, adds a relaxed lid shape, reduces secondary highlights and varies iris and sclera attenuation near the lid. Reopening the six local studies passed 21 checks. The 64 tear and skin control points coincide before subdivision. Portrait, Soft and Eyes retain the same seed, lights, camera, base topology, UVs, garment fit and 56 samples. The adjusted shots use a fixed gaze. This verifies a static fit only. The stock study uses no family photographs.

December 31, 2026 · SD-200 · **HOLD**. Paul chose the [ArtSyndrom3 tutorial](https://www.youtube.com/watch?v=Z0ea1XBzIx0) and flagged plastic shine. Followed the transcript, using the free Genesis 9 content and an isolated local pipeline. The tutorial describes a textured preset without naming the person. Ty is the selected **stock adult** for testing the surface. The Photo 5 subject still needs a convincing age-appropriate model. The previous five pairs remain unapproved.

### Local evidence

- Daz Install Manager recorded Studio 6, Starter Essentials parts 1–3, default resources and PostgreSQL CMS. Studio reported 6.26. Installed the 11 verified Diffeomorphic files under Scripts in the public Daz content library on this PC. Left existing menus and the open Blender session alone. No family reference sent to a service. No added purchases, integration, player builds, animation, game footage or publication.
- Staged [Diffeomorphic 5.2.0](https://diffeomorphic.blogspot.com/2026/08/diffeomorphic-add-ons-version-520.html) for Blender 5.2.1 in the isolated Tutorial/Bridge folder. Archive SHA-256 `7c4fe4a70da8c4a300d191fda0facf219574629281ab51e71d4015d961f77f8c`. The profile check and manual base import only established compatibility. The subsequent actual Studio pairs went through Easy Import with DBZ fitting, BSDF for Cycles, separate materials, Expressions and Body requested. All eight meshes arrived, including shirt, shorts, separate eyes, tearline, lashes, mouth and brows. The merged skeleton has 236 bones. The automatic Expressions selection returned zero expression morphs. The two static looks came from Daz itself.
- The local Studio scripts use a blank named instance and a private adaptation of the Diffeomorphic base resolution writer. No thumbnails. Neutral and Smile used the same actor, garments and materials. Verified the saved DUF controls against DBZ vertex positions. Exactly 4,423 vertices matched the seven expression masks. The left and right mouth corners rose 2.52 and 1.95 mm. The other 20,759 figure vertices and both garments were unchanged. These are two static shapes, with no timeline or speech test.
- In Downloads, open **Space Dragon Asset Review / Face test / Genesis 9**. Original uses the imported materials. Neutral uses D, NM, R and SO maps for the head and body, blue-channel scattering, separate lash opacity and 975 brow strands. Smile adds the seven controls. Portrait adds a custom 125,102-strand short groom. Soft adjusts only the two skin materials on the same portrait. Upper-shirt clearance uses an outside shrinkwrap. For the smile, the 11,033 sampled vertices above 1.23 m had a minimum estimated gap of 2.95 mm in body local coordinates. This check excludes the lower body and does not certify a complete fit.
- The first preview ran out of memory in subdivision at the imported render level 4. All comparison scenes cap subdivision at 2 and Cycles textures at 2048. The four head input maps are 4096 square. Original, Neutral and Smile use 36 samples. Portrait and Soft use 56. The fitted source scenes and material inputs remain separate. The .blend files reference this PC's Daz library and Blender resources. They are for local inspection only. The interactive game license, gameplay appearance, phone hardware, animation and owner approval remain unverified.
- Face test / Blender study is an independent MakeHuman comparison of Photo 5. Its Everyday and Suit files reopened with packed textures. These still show a glassy inward gaze, a dark mouth opening, an abrupt hairline and uneven suit trim. The old head and outfits remain review-only. Never label these as Genesis 9 outputs.
- Storage cleanup removed 3,706,611,378 bytes of generated WebGL, shader and Burst caches and 1,002,617,904 bytes across 35 silent scratch clips. Verified all 70,324 source video packets against surviving films before removing the spools. Preserved individual audio, review copies, players, Daz packages, licensed art, source files and both protected spacecraft files. Left the Unity import databases in place. No reimport run.

### Reproduction

Local scratch under artifacts/approval/Tutorial holds Bridge, Studio, paired Studio validators, the separate fit logs and storage receipts. No Daz files, family references or likeness media enter Git. In an isolated, offline factory Blender process with scripts disabled, use tools/asset-review/genesis_review.py with the library, paired scene DUF and a fresh output folder. Then genesis_still.py takes the fitted blend, library, new PNG, before/after/hair, width, samples and angle. For the matched pair use 832, 56 and 9 degrees. genesis_surface.py takes the review folder and the stems Portrait and Soft. Preserve existing results by using a new folder. Paid options and optional animation sections were skipped.

## Anatomical base

December 31, 2026. SD-200. **HOLD.** Paul reported worse likeness quality and singled out artificial skin, eyes and smiles. The family studies are diagnostic. The static Photo 5 experiment is separate, unapproved and does not replace any gameplay asset. All other faces remain at the base study.

- In the private Downloads review, open Face test/Compare.html. The two new files have 218,924 and 284,100 triangles. Press B to compare the same view of the prior MakeHuman trial in everyday clothing or the fitted suit. Edge verified the exact study/control/study identifiers in both outfits. Both study GLBs passed glTF validation with zero errors and warnings. Face test/Photo 5.png is a local Cycles still. The viewer uses simpler shaders. The smile, eye focus, uniform skin and hairline remain unresolved. No Unity comparison was attempted during HOLD.
- The test replaces the stock iris appearance with an independent radial mesh, fits separate upper lashes, moves the jaw helpers and adjusts lid, cheek and lip positions. The still uses a transmitted outer eye shell and subsurface skin. Browser shading approximates both. Keep the original 10 studies in Anatomy and the 10 Natural controls. Both sets passed the glTF validator and viewer byte checks. The 10 local Quick Look conversions passed OpenUSD package and ARKit checks. The newer Photo 5 test is separate. Phone hardware and transfer were not tested. Nothing was published.
- Family.html has the five pairs of controls and trials. Press B to compare Natural with Anatomy. Face loops uses the original control edges on the smoothed face. The MakeHuman body has 13,378 quads before subdivision and removal of hidden clothing surfaces. The adult stature-to-head ratios are 7.77 and 7.59. Child ratios are 5.83 and 5.45 based on provisional age and height presets. The neutral stance retains arms separated from the torso. The exposed surface above the chin, both eye layers, lashes, teeth and tongue match exactly across each pair. Differing collar masks hide some under-jaw geometry. The check_humans.py script verifies the control graph, closed body cage and paired surfaces. No rig, speech, motion, device performance or final shader approval.
- The photo labels belong only to the owner-directed local study. The geometry uses local landmark distances. There are no projected portrait materials in Anatomy. MPFB macro targets supply a continuous base with an age control. The girls share the same base and fitted measurements with different styling and static expression deltas. The clothes and eye parts derive from the [system assets](https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html) with separate custom suit panels and strand meshes. Archive/Life-layered preserves earlier review metadata and sheets. Life, Natural and earlier raw models were retained.
- Reproduction uses Python with NumPy, SciPy and Pillow. In artifacts/approval keep Base with its verified inputs and manifest, BaseCore with system.zip and pinned deltas, BaseHair/fibers.png and BaseWear with its proxy and texture files. Keep local-fit.json and the numeric point sets private. Run tools/asset-review/human_review.py with the Anatomy directory, check_humans.py with its parent and eye_study.py with a fresh test output directory. Use the existing prepare.py labels option for Family.html. The separate focus_review.py takes the review root and test directory and copies the freshly bundled studio.js from the family viewer. Softbox.py runs in an isolated factory-startup Blender CLI with a clothed GLB, output, width, samples and angle. Only data assets were loaded from the downloaded archive. The system archive SHA-256 is b542127a8e25547c7c29c19f2d1d2adb9a664c80396ecd694095dbc8028a0107.
- Vendor comparison only. [Reallusion specifications](https://www.reallusion.com/content/characterspec/) separate crowd assets from close-up avatars. [Kids Vol. 1](https://actorcore.reallusion.com/3d-character?asset=kids-vol-1) uses ActorBUILD. [Headshot 3](https://manual.reallusion.com/Headshot_Plugin/ENU/3.0/04-Image-Mode/Generate-Character-User-Interface.htm) has child presets. [CC5 requirements](https://manual.reallusion.com/Character-Creator-5/Content/ENU/5.0/04-Introducing-the-User-Interface/System-Requirements.htm) exceed available graphics memory and storage. Consider a single authorized trial on adequate hardware. No licenses checked out, third-party photo submissions, gameplay, publishing or game builds.

## Layered portraits

December 31, 2026. Preserved the prior Tripo-based geometry as Life with a deeper smile cavity, discrete teeth in four open mouths, corneal and lower-lid films, fitted neck surfaces, lower collars and adjusted clothing. All ten passed the local geometry checks and glTF validator. These are superseded studies only. Do not infer realism from topology and file checks.

## Phone review

December 31, 2026 · SD-200 above e446d181. The Windows shortcut and 127.0.0.1 helper target the PC. No public, LAN or cloud access enabled.

* The private Phone directory has one portrait-format overview and five individual review sheets laid out from the checked WebGL renders. The views use the existing ten Natural GLBs. Geometry and clothing are unchanged.
* OpenUSD 26.3 repackaged those assets as self-contained USDZ files for Quick Look. Checked source hashes, geometry counts, ZIP integrity, dependency closure and reopening. All ten passed the OpenUSD ARKit compliance checker without errors, failed checks or warnings after encoding the tangent normal strength in each normal map. The private register SHA-256 is `eb8f51176f8a23574f77dece2302443c62272a3695fef639add4ffafbf6c3c14`. Material conversion approximates vertex tint on textured surfaces. The GLBs remain authoritative.
* A separate touch viewer was tested locally with intercepted file responses in Edge at 390 × 844, 740 × 360 and 320 × 568. It initially requested no GLBs. Touch drag, pinch, full body, outfit change and still fallback were exercised. No hosting or outside delivery. Native appearance and physical phone access are NOT TESTED.
* The owner's private delivery choice is OPEN. Do not upload or share these likenesses by default. The hold on production remains in effect.

## Natural smiles

December 31, 2026 · art/people-first above a6875215 · IMPLEMENTED and locally VERIFIED for static inspection. Owner review OPEN. Game work, videos and release remain on HOLD.

**Review.** Open Space Dragon Family 3D on the desktop and choose Everyday or Suit. Press B for the previous smile, then B to return. Manual rotation, pan and zoom persist across revision and outfit changes for the same person. Choose Close-up and Side light for the lip edges and hairline. Family.jpg shows both outfits. Family-Comparison.jpg and Family-Angles.jpg show the differences and the profile views. Each full body has its own framing.

**Work.** Checked five source meshes and the matching rig records in Tripo Studio. Reused their existing geometry and material maps locally. No new generation, uploads, spending or publication. The local landmark fit now reduces jaw opening, draws in the corners with independent offsets, softens the cheek folds and raises the lower lids. Photo 4 has a closed smile. Photo 3 and Photo 5 keep some teeth visible. The other two models share the same face as requested. The light suit color is OPEN. Added uneven locks and fine hairs along the hairline, reduced the pale streak in the short fringe and matched the lower neck color to the original Tripo material. A second texture coordinate set controls local roughness across the T-zone, lips and cheeks.

| Check | Evidence |
| --- | --- |
| Local inventory | Natural has ten GLBs with 663,241 to 794,782 triangles and 13,755 to 20,009 scalp strands each. Refined retains its ten archived checksums. The previous viewer metadata and stills are in Archive/Refined-a6875215. All models, private inputs and fitted data remain outside Git. |
| Format | Khronos validator returned zero errors and zero warnings on 20 GLBs. All files match the bytes in the viewer. Checks.json SHA-256 `f75bcfa73ad9239f4ea615b522e2dd62f54a317ca2b0297b39196b207443ec44`. Register SHA-256 `f426eefb91f181554ade032326e143594daa3b3893246d95bbedac1e09c4e461`. |
| Surface checks | check_portraits.py found zero open or over-connected edges in each defined front face region. Both looks matched cornea, brow and lash positions within 0.0001 mm. The shared central face matched on position and color. Each mouth had a varying roughness map. At least 95% of sampled mouth vertices within each pair had a nearest vertex on the other outfit within 0.167 mm. Maximum distance was 1.64 mm. Tessellation differs across outfits. These distances measure sampling, not resemblance. |
| Expressions | The deformation on a 137 by 151 grid around each mouth had a positive planar Jacobian at all samples for the fully weighted fit. In fixed front projections at 0.14 mm pitch, dark mouth and light enamel area estimates decreased for all ten models across three thresholds each. These color estimates cannot establish naturalness. |
| Viewer | Windows Edge software WebGL rendered all 10 new files and five earlier front views. The local link passed orbit, zoom, side lighting, Pigtails suit download hash and comparison tests. The cropped viewport matched exactly after returning from B and outfit changes. A separate offline profile passed note isolation and export, wireframe, light and narrow layout checks. |
| Limits | The smiles are fixed. Tooth edges rely on color and relief. Some hair masses look solid in profile and skin retains traces of baked lighting. Review the fringe, nose shadow, mouth and collar at close range. No rigging of these exports, Unity integration, game builds, video, mobile device test or hardware timing. |

**Next decision.** The owner reviews the likeness, expression and outfit of each study separately. Do not resume production without further direction.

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
