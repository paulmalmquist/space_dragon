# Graphics and performance standards

[SD-167](../decisions/2026-12-27-graphics-performance.md) · December 27, 2026 · [Worked examples and checks](../reports/2026-12-27-graphics-performance.md)

**Judge the scene from the camera the player uses.** Before changing anything, name one visible problem and save a baseline. Change one thing, compare the same view in motion, then time the same route. Keep the cheaper version if players cannot see the difference. Keep the old version available until the candidate passes.

Paul asked us to adopt these lessons. The scene examples and checks are engineering guidance. Individual feature settings remain proposals until tested. Timestamps link to [Isto Inc.’s guide](https://www.youtube.com/watch?v=fBQvL5YR3eg). Route targets come from Space Dragon.

## 1. Put geometry where it changes the picture

- [02:02 · Modeling](https://www.youtube.com/watch?v=fBQvL5YR3eg&t=122s) and [03:22 · Materials](https://www.youtube.com/watch?v=fBQvL5YR3eg&t=202s). Start in metres with a readable silhouette. Model the window recess, curb lip or wing edge that changes the outline, parallax or shadow. Use a normal map for fine relief such as pores and grain. Inspect in neutral light and then in the scene at normal play distance.
- [02:32 · Level of detail](https://www.youtube.com/watch?v=fBQvL5YR3eg&t=152s). For repeated or distant objects, simplify a copy. Keep the pivot, scale and main outline. Set [Unity LOD Group](https://docs.unity3d.com/6000.0/Documentation/Manual/class-LODGroup.html) thresholds by the fraction of screen height the object occupies. Approach and retreat at play speed, including zoom. Check popping, shadow changes and disappearance. Count triangles and draws at each transition, including any cross-fade overlap.
- Keep collision and interaction state independent of visual detail. Protect the active rig, clips, attachments and animated bounds. In chase view, if the dragon fills the same area throughout, a distant LOD may never run. Profile repeated rocks and a separate lower-cost hero mesh independently. Preserve the reticle, threat cues and active spelling under fire.

## 2. Make surfaces reusable and check what the shader reads

[04:45–07:57 · Material intake and reuse](https://www.youtube.com/watch?v=fBQvL5YR3eg&t=285s). Record provenance and license in the [asset pipeline](../ASSET_PIPELINE.md). Inspect the actual exported maps. Keep illumination out of base color, use sRGB for color and linear data for masks. Import tangent normals as normals and check a raised edge under a moving light for inverted relief. Compare a matte surface and a shiny surface under the same sky before grading.

[09:13 · Trim sheets](https://www.youtube.com/watch?v=fBQvL5YR3eg&t=553s). Group repeated building parts by use. Let window frames, sills and fascia sample different strips of one shared surface. Match texture scale, leave padding and check seams and bleed at smaller mip levels. Keep unique UVs for features that need them, such as a hero face. Compare material slots, batches and resident textures. Sharing a sheet alone cannot guarantee fewer draws.

[10:16 · Channel packing](https://www.youtube.com/watch?v=fBQvL5YR3eg&t=616s). Pack scalar masks together when UVs, resolution, filtering and compression suit them all. Record the destination shader, channel order and any factors. A white **roughness** value is rough. White **smoothness** is smooth. For equivalent normalized values, `smoothness = 1 − roughness`. Convert once.

| Destination | Red | Green | Blue | Alpha | Correct binding |
| --- | --- | --- | --- | --- | --- |
| [glTF 2.0](https://registry.khronos.org/glTF/specs/2.0/glTF-2.0.html#metallic-roughness-material) with shared ORM image | Occlusion | Roughness | Metallic | Unused | Reference the image for both occlusion and metallic-roughness. Let glTFast handle native imports. |
| [URP Lit, metallic workflow](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/shaders-in-universalrp-channel-packed-texture.html) with metallic alpha as smoothness source | Metallic | Occlusion if supplied | Unused | Smoothness | Disable sRGB. Assign to Metallic and also to Occlusion only when green contains valid occlusion. |

First Contact’s four dielectric masks have zero RGB and smoothness in alpha. Leave their Occlusion slot empty. Binding green would darken the entire surface. Run `node --test tests/unity-surface-packing.test.mjs` for these specific materials. Verify final compression and highlights in the player. Record file size separately from runtime texture allocation, including format, dimensions and mip levels.

## 3. Choose lighting by what moves

[12:38–16:46 · Lighting, pipelines and bounce](https://www.youtube.com/watch?v=fBQvL5YR3eg&t=758s). Work in the project’s current URP version. Establish the sky, key direction, exposure, contact shadows and indirect fill before adding effects. Compare with post effects off. Check readable faces, road markings, silhouettes and highlights. Keep generated settings in their owning Unity setup code.

| Situation | First technique to test | Fail the comparison if… |
| --- | --- | --- |
| [16:46 · Stable rooms and scenery](https://www.youtube.com/watch?v=fBQvL5YR3eg&t=1006s) | Bake stable contributors. Check non-overlapping, padded lightmap UVs, lightmap density and memory. Rebake after geometry or lighting changes. | Seams leak light, objects float or moving the pod lid leaves a fixed shadow. |
| [17:45 · Moving people and vehicles](https://www.youtube.com/watch?v=fBQvL5YR3eg&t=1065s) | Test mixed light with baked bounce and realtime direct shadows. Cover the travel volume with light probes, denser on both sides of doorways or shadow boundaries, outside solid walls. | Crossing the threshold produces a brightness jump, light from the wrong room or missing contact shadows. |
| [18:44 · Reflective surfaces](https://www.youtube.com/watch?v=fBQvL5YR3eg&t=1124s) | Use a baked or deliberately refreshed reflection probe for local surroundings. Check influence bounds and blending. Measure refresh spikes before increasing frequency. | Paint or glass reflects the sky indoors, pops between rooms or causes a hitch. |
| [19:05–20:24 · Changing light and advanced rendering](https://www.youtube.com/watch?v=fBQvL5YR3eg&t=1145s) | Compare a simple realtime key and authored ambient light first. Evaluate changing indirect light only if the scene needs it. Use offline ray or path tracing as a reference when useful. | A still looks better but flight or driving loses clarity, stable edges or frame pacing. |

Runtime-generated streets need a reproducible static layout before a bake can correspond to them. Check the built scene after reload. A reflection probe supplies specular surroundings. Light probes supply diffuse indirect lighting for moving objects. Neither substitutes for the other.

## 4. Check appearance and frame pacing together

[01:11 · Offline versus interactive rendering](https://www.youtube.com/watch?v=fBQvL5YR3eg&t=71s). Use the actual player on the Lenovo with hardware acceleration. A rendered movie, Editor view or software renderer can illustrate an issue. Only a timed live run can qualify that player for the device target.

**Working targets** from the shared [master list](https://github.com/paulmalmquist/space_dragon/blob/82251e7ee979148343e7cdfb35b76f9834990aa6/docs/plans/MASTER_LIST.md), [quality loop](https://github.com/paulmalmquist/space_dragon/blob/82251e7ee979148343e7cdfb35b76f9834990aa6/docs/plans/quality-loop.md) and [visual trial procedure](https://github.com/paulmalmquist/space_dragon/blob/82251e7ee979148343e7cdfb35b76f9834990aa6/docs/plans/astra/19-visual-uplift-on-the-lenovo.md). These are project targets, separate from measured results and owner approval.

| Windows player at 1366 × 768 | 95th percentile frame interval | Full minute goal |
| --- | ---: | --- |
| House / The Hum | < 16.7 ms | Zero frames over 33 ms |
| Town Drive, continuous driving | < 33 ms | Zero over 33 ms and mean of slowest 1% < 25 ms |
| Dogfight, active combat | < 33 ms | Zero over 33 ms |

1. **Match the runs.** Record build ID, device, GPU, graphics API, quality tier, output size, render scale, frame cap, scene, route, camera and switches. Keep the same inputs, lighting and warmup. Time independently of filming, competing builds and fixed-step capture. For Web players log browser and actual backend separately. Never pool WebGPU, WebGL2 and Windows samples.
2. **Time the action.** Start at the first interval of the named activity. Include the frame crossing 60,000 ms. Never join short stretches across unrelated activities or a pause. Report incomplete windows as such. Keep a separate record of cold load, scene cuts and worst transitions. Preserve hitches. Repeat suspicious results and compare in reverse order before attributing a speedup.
3. **Report frame times.** Give interval source, count, duration, median, p95, p99, worst, count above 33 ms and slowest 1% mean. For sorted intervals use one-based rank `ceil(p × count)` for p95 and p99. Average the largest `ceil(count / 100)` for the slowest 1%. Unity update intervals, display presents and GPU timings answer different questions. Mark unavailable counters unmeasured.
4. **Find the cost.** Compare CPU and GPU timings where available, draws, triangles, texture and lightmap memory, loading and build size. If reducing render scale helps, isolate pixel costs such as shadows, transparency and post effects. If it does little, inspect CPU work, draw submission, skinning and geometry. Check caps before drawing conclusions. Retest the chosen changes together at the original settings.
5. **Decide.** Run the affected tests and route. For shared house/street trials, compare fixed house views and 17 drive views in both orders with two independent blind judges. The automated screenshot check can veto, never approve. For temporal filtering, also compare a 10-second drive at 40 mph for wire shimmer, smearing and readable dashboard text. Distinguish AI results from human review. Keep a trial off on regression, new frames over 33 ms, missed comparison thresholds, lost readability or missing evidence. A change can avoid new hitches while the route still misses its absolute goal. Record both outcomes and the rollback in the [receipt](../templates/VERIFICATION_RECEIPT.md).

## Practical follow-ups

- **Street trial, PROPOSED.** Start with one repeated façade along the drive. Compare a recessed frame and shared sill trim against the flat opening, then simplify the far mesh. Use the same cabin approach, a side view and a return pass. Reject bright seams at a distance, repeated stains that reveal tiling, and disappearing frames. Measure material count, visible triangles, texture allocation and driving time before extending to the block.
- **House trial, PROPOSED.** Walk from a warm room into the cooler yard. Check a neutral object, the moving character and the shiny pod separately. Change diffuse probe coverage first, then reflection coverage, keeping exposure fixed. Reopen the scene and repeat the lid animation. Log bake size, first-use stalls and the house minute.

The [source log](../reports/2026-12-27-graphics-performance.md#tutorials) identifies the follow-up lessons and version substitutions. The [quality gates](QUALITY_GATES.md) define what can be called verified.
