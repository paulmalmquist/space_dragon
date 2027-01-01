# Oscar in the cockpit

**SD-197 · December 29, 2026 · Windows local speech verified · Awaiting player review.** The cloud path is incomplete. No release approval, provider purchase or deployment.

## Play and watch

The local package is in `Downloads/Space Dragon OSCAR`. Open `Start Oscar.cmd`, hold **Left Ctrl** or **R3**, speak a short request and release. Press **/** to type, **F6** for voice controls or **Backspace** to cancel. The arrow keys immediately return steering. Other launchers select reduced motion, local adult hands-free testing or the live combat cockpit. Use the diagnostic menu's item 11 after a new combined build, or F8 on the Story title. The trial loads Dogfight without changing campaign progress. The production dogfight uses the same controls in cockpit view (**V**).

[Character and provisioning](../../story/oscar/README.md) · [Pilot actions](../../plans/OSCAR_ACTIONS.md) · [Recorder](../../../tools/unity/oscar-voice/README.md) · [Hashes](sha256.json)

The local file `Oscar.mp4` is a single 34-second development-player take with 2,040 frames, H.264 at 1280 × 720 and 60 Hz, AAC stereo at 48 kHz. Both tracks decoded through the last frame. Peak audio was −0.8 dB. The observer captures rendered frames, the game's offline mix and local voice samples, using the capture clock for both game and audio. It injected Windows synthetic pilot speech into the recognizer and used a virtual keyboard to steer. It did not call a flight action. [Film events](film-events.csv) · [Flight measurements](film-metrics.json)

| Time | Observed in the player |
| --- | --- |
| 0:01 | The pilot asks if Oscar is scared. Oscar answers in local synthesized speech. |
| 0:06 | The pilot requests a barrel roll. The camera follows the native roll through nearly 2π. |
| 0:09 | Market Moon request, course display, alignment, engine charge and fold. |
| 0:19 | Orbital scene, port and atmosphere appear. Oscar confirms arrival after deceleration. |
| 0:26 | The pilot requests home, then interrupts the departure. |
| 0:31 | Manual right-arrow input changes heading by 82.09°. Location remains Market Moon. |

## What changed

The cockpit submits bounded, typed requests through a local parser and director. The game owns motion, targeting, repairs, jump validation and completion. Distinct start, completion, rejection, failure and interruption records include command parameters and a current state snapshot. Only explicit movement phrases dispatch maneuvers. A recent-ID cache rejects duplicate delivery. Local cancellation does not wait for a network response.

The trial chart contains Earth and five off-world stops from the story. The four working names remain PROPOSED. An eligible first signal opens Market Moon. The full campaign has no later live interplanetary checkpoints yet. The diagnostic chart unlocks orbital approaches without granting any rewards. The scene stays loaded through the existing fold displacement. A landing settles on an orbital deck. No planet surface or new mission completion is implied. The objective route uses the approach beacon. A fictional flight log can store current, previous and visited world IDs alongside front-door preferences scoped by save slot. The trial uses memory only. No transcript or recording is persisted. Save serialization was tested in state logic, not in a full cross-chapter round trip.

The existing Windows player includes the voice helper. Local speech uses the installed English Windows recognizer and filtered synthesis. The optional authenticated [Convai relay](../../../tools/unity/oscar-convai/broker.py) accepts seven predefined fictional conversation topics. It reconstructs approved game context and buffers returned PCM. It cannot dispatch methods, write saves or send microphone data. The local game executes explicit commands and voices their actual outcomes. Remote action proposals are discarded. The provider sees a snapshot on a permitted question, not a stream of every action or frame.

## Verification

| Check | Result |
| --- | --- |
| Dogfight reference compilation | Passed, zero warnings and errors. |
| .NET Dogfight state tests | 702/702 passed, including 77 Oscar tests. Math shim, separate from the Unity runner. |
| Campaign suite | 143/143 passed. |
| Broker and provisioning | 10/10 offline checks. Private profile dry run passed. No account operation. |
| [C# to Python relay](../../../tools/unity/oscar-convai/check_transport.py) | Passed. Four local calls produced three distinct requests to the fake provider. Checked signed PCM, unknown fields, duplicate suppression, ignored foreign action, rejection of undiscovered Viera and recovery. .NET field serialization stood in for Unity JsonUtility. |
| Windows helper | 24/25 synthetic phrases exact. The one variation retained the negation. Four malformed or silent inputs rejected. |
| [Flight checks](flight.txt) | 92/92 across 31 requests including dock, orbit, loop, manual intervention mid-charge, Hatchery and the previous stop. |
| [Combat checks](combat.txt) | 30/30 across 13 requests including actual contact, scan, follow, evasion, damage reports, locked destination and refusal under fire. |
| Repository foundation and retained web labs | Foundation and skill mirrors passed. 562/562 Node tests and the TypeScript/static build passed. Native Chrome passed 73/73 development and 11/11 production cases. Development ran in two batches (26 and 47), with traces off in the second to conserve disk space. These exercise the web prototypes separately from the Windows cockpit. |
| Python repository tests | 135 run, 131 passed, four skipped for missing symlink support or LFS geometry. Used committed LF bytes for the SVG equality check. Reference inventory verified, 18/18. |

The [gameplay revision](https://github.com/paulmalmquist/space_dragon/commit/51e4eb3dc762181b4da99dd83967aa7ae1fe0324) matches the Windows take. The later relay check and receipt do not change the player. All six files in the local checksum manifest matched after packaging.

First passes exposed pointer drift on startup, a mismatch between speech time and the capture clock, and the orbital boundary overriding a maneuver near Earth. After fixing these, both the active timed route and final film recognized 5/5 requests with no incorrect actions. Four completed and the fifth, home, was intentionally interrupted. The roll and requested outbound trip both finished. Neither the camera nor the player left the cockpit.

### Two uncaptured minutes

Same Windows player, 1366 × 768 window, 60 fps cap, 3,600 measured frames each. The [active run](live-metrics.json) and [quiet run](idle-metrics.json) both had the speech helper loaded. This comparison measures incremental activity, not the total memory cost of installing voice support. These are single runs, not a hardware guarantee.

| Run | FPS | Median ms | p95 ms | Max ms | Over 33 ms | Unity allocation change | Managed heap change |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Active | 59.991 | 16.672 | 17.355 | 26.560 | 0 | +1.653 MiB | +1.152 MiB |
| Quiet | 59.984 | 16.665 | 17.273 | 18.401 | 0 | +0.015 MiB | −1.762 MiB |

[Event measurements](live-events.csv) show a median **321 ms** from the last audible synthetic pilot sample to the first audible response PCM, range 281–459 ms. The threshold was −40 dBFS. This excludes microphone, loudspeaker and cloud latency. End of recognition input to observed maneuver start took 69 ms for the roll and 104 ms for Market Moon. Decoded intent to observed acceptance took 3.9 and 7.9 ms respectively. Five requests are insufficient to estimate accuracy across speakers or rooms.

### Build boundary and remaining work

The deliverable uses the existing Unity 6000.6.7f1 URP nine-scene Windows x64 Mono export (LIFELIKE), with newly compiled Dogfight and FrontDoor assemblies plus OscarSpeech.exe. A private observer copy used the same gameplay DLLs. The downloadable player has neither observer and started the local helper in a separate smoke launch. Source manifests and DLL hashes matched. The original build stamp identifies the base export. The Windows package was assembled incrementally because free space was below a gigabyte. No fresh full Editor export, Unity EditMode run, WebGL play, XR, microphone or physical controller test is claimed.

No installed SDK or usable Convai account credential was found. Unity's registry returned HTTP 401 for the 5.1.0 archive. The [SDK installer and opt-in adapter](../../story/oscar/SDK.md) await authenticated installation and compilation. The private character was not created online. No live voice, streaming, commercial voice approval, remote action or billing test was possible. Actual cloud usage was zero. An estimate per turn needs account pricing. Keep the local fallback enabled. Next validate a real headset, signed-in private character and live latency, followed by a clean Editor build. Production identity, retention and parental consent review remain open. Do not enable cloud audio for children.
