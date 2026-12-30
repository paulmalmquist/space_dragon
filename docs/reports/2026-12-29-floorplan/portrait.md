# The Hum · Portrait and aerial review

December 29, 2026 · SD-194 · lenovo/seated on 90646b17 · [Earlier chapter](chapter-one.md) · [Animation search](free-motion.md)

## Scope

The private Unity 6000.6.7f1 Windows player uses the same shared Tripo family snapshot as the preceding take. SPRING confirmed the fit in d6ac2b0d. SEATED owns the Story changes. The existing LIFELIKE development player was copied privately and its Story assembly was compiled locally against its own Managed references. The development stamp identifies the base. No change to the shared export. No new Editor build, EditMode run, external likeness job or publication.

- Grade the existing skin occlusion mask in UV1, which is calibrated relative to the eyes. Add definition at eye sockets, the nose, lip corners and chin, and lift the cheek. Use cooler overhead and warm reflected light during flight. Existing shading still handles the normal map, skin scatter and hair.
- Relax sustained expressions, coordinate rounding with spread vowels, and separate Luke's upward glance and response to Dad. Stagger reactions before takeoff. Use the existing fitted shapes. The free animations were inspected separately and are not present in this film.
- Close the outer fingers ahead of the index, give the small hand a short lead, account for glove thickness and solve hand closure from relative displacement. Reduce lateral spacing in flight. Compare the vector between solved wrist joints to the requested vector between targets, after animation and arm constraints.
- Repack the flight town with 42 SD-172 Tripo homes using one new submesh. Keep the original road plan, flight path, water, lights, ring positions and save logic. The packed town grows from 13,475,326 to 16,112,398 bytes and adds 2,111,280 bytes in four JPEG pages. The district contains 49,968 triangles before subtracting retired geometry. The roadside strip behind Luke has 12 new shopfronts, three-dimensional canopies, mullions, parapets and mechanical equipment. Thirteen parked vehicles reuse the five Tripo car models. The storefront and parking mesh contains 11,354 triangles. Most background blocks still use the cheaper procedural scenery.

The first flight sample exposed a late problem. During the last half second before landing the shorter arms ran out of reach, with a maximum observed error of 63.9 mm. The revised descent narrows the formation as the boots seek the floor. The parents bend their knees early instead of waiting for their feet to land. The revised camera also raises the viewpoint over Luke's glove. The earlier 350 s take is retained separately in artifacts/shoot/Portrait.

## Reproduction

After tools/story/town.py and tools/story/lakeshore.py run python tools/story/flight_homes.py then python tools/story/shops.py using NumPy and Pillow. The shop lettering uses Arial Bold and Georgia Bold on this computer. The lot indices assume the existing 4,102-house bake. A change to that layout requires rechecking the lot selection. Use the revised town.sds and both town_district and both town_arcade pages together. The two manifests in artifacts/shoot/Touchdown/source.json and artifacts/shoot/Pickup/source.json distinguish the continuous capture and final flight shot. The latter matches the corrected source.

The normal Story assembly and its private recording variant compiled with the two existing obsolete Unity API warnings in StoryShots.cs. The local observer adds no interaction. It logs wrist measurements every 12 frames in flight and every frame near touchdown. Commands on this computer follow.

    python artifacts/shoot/verify.py
    python artifacts/shoot/prepare3.py
    python artifacts/shoot/shoot.py full Touchdown --width 1280
    python artifacts/shoot/contact3.py
    python artifacts/shoot/deliver3.py
    python artifacts/shoot/shoot.py lift Pickup --width 1280 --seconds 76
    python artifacts/shoot/segments.py
    python artifacts/shoot/edit.py
    node artifacts/shoot/check2.cjs

The four story-data checks in node --test tests/story-data.test.mjs passed. The new test_flight_town.py checks that exactly 42 whole lots were retired, the replacement indices and textures are valid, and the district fits the geometry budget.

## Player results

The continuous Touchdown take ran to the next-chapter card. All five suit markers, three scans, the map, takeoff, all seven rings and landing were present. There were 21,002 frames in 350.033 s at 1280 × 720 and a 48 kHz stereo StoryVoice mix. Automatic play advanced through the yard walk and town selection without manual input. The observer logged missed-yard and missed-town-selected for the two manual checks. No verification of manual controls, saved progress or release quality is implied.

The first pass through landing showed the largest error on the Paul and Lyla pair. In the corrected run all four pairs stayed closed in the observed flight samples. The maximum wrist-vector deviation from launch until approach was 1.2 mm. All 304 approach and 316 grounded measurements rounded to 0.0 mm at 0.1 mm precision. These measurements concern the wrist bones and do not measure fingertip penetration or skin deformation. Review the close-up near 1:28 for the grip and the angle near 4:54 for the landing.

The initial timing process exited before writing its sample table. A fresh matched run used the private Windows player on AMD Radeon (TM) Graphics at 1280 × 720, no recording, one launch per version. The private FrontDoor observer loaded beat 8 directly. Sample Time.unscaledDeltaTime from seconds 14 through 24. Restore the normal player copies after the comparison. Local evidence in artifacts/shoot/PerfFlight and airlive2.log.

| Run | Sample count | Mean fps | Median ms | p95 ms | p99 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Baseline 90646b17 | 893 | 89.27 | 10.98 | 13.44 | 15.12 |
| Revised flight | 930 | 92.94 | 10.57 | 12.80 | 14.93 |

This short comparison covers the start of the flight only. It predates the shop UV orientation correction and the final camera change later in the route. It does not establish a general speedup.

## Picture review

At 4:28 the stores had been bright rectangles behind Luke. The replacement row shows separate windows, awnings, lit interiors and parked vehicles. The first review exposed mirrored lettering and an overlap in projection between a boot and Luke's face. Reverse the horizontal facade texture coordinates for the camera looking toward negative Z and track Luke's actual eye position during that turn. These changes leave the characters' physical paths untouched.


## Final local movie

The finished movie uses the continuous Unity chapter plus a second Unity recording for the corrected shops and camera. The pickup replaces frames 15,083 through 16,335 inclusive, a 20.883 s section between existing cuts. Takeoff and rings four through seven all gave the same offset of 12,186 frames. Video outside this section was stream-copied. The AAC stream hash and all chapter times stayed identical. Checked every frame timestamp, complete FFmpeg decode, both cut boundaries, forward lettering on the signs, the conversation framing and the closer formation at touchdown. Edge passed playback, 11 chapter links, nine comparison links, half speed and 390 / 1300 px width tests.

Downloads/The Hum - Portrait/The-Hum.mp4 is 303,597,699 bytes. SHA-256 62e2cc3f0fed95d5adba9fce1c77f701017530f92ce7aa2317ee16c9e79bbc6c. Compare.html also requires The Hum - Seated/The-Hum.mp4 in the adjacent folder. Intermediate silent encodes, temporary splice files and raw mixes may be retired after verification.

The dialogue shot now includes both faces and their joined hands. Facial detail remains limited at this distance. Inspect finger overlap, the eyes in dim scenes, canal sparkle and the simpler distant buildings in the next shared build. The result remains a development preview with glyph prompts and build overlay. Photorealism and release approval remain open.
