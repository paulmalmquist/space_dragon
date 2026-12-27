# Prompt 16: dragon boarding, Mommy's party block and the helmets, on the Lenovo

**Tracking:** SD-161 to SD-164 · written December 27, 2026 · the Lenovo, **Local** · start from `build/together`

**Paste:** `Read docs/plans/astra/16-boarding-and-party-guard.md on build/together and do it.`

Paul asked on December 27 for four things: Mommy's block covers the whole party while everyone else's covers only themselves; Mommy packs the supplies before a mission; helmets on everyone, sleek rather than toy-like; and, in the Dogfight, a family member who leaves the dragon, docks onto an enemy, takes it apart and flies back in on demand, with the camera following them. The cloud built the rules, the camera handoff and their meters outside Unity ([decision](../../decisions/2026-12-27-party-block-supplies-helmets-boarding.md)). Only Unity can put them on screen. All rules from [this folder's README](README.md#rules-every-prompt-shares) hold, including the [cloud build budget](../quality-loop.md#cloud-build-budget): build on the Lenovo, not in the cloud.

## What's already there

| Piece | File | Proof outside Unity |
| --- | --- | --- |
| Boarding rules: aboard, deploying, flying, docking, dismantling, returning, boarding | `Runtime/Dogfight/BoardingState.cs` | `BoardingStateTests` (13 cases) |
| Camera that follows the member out and hands back to the chase view | `Runtime/Dogfight/BoardingCameraState.cs` | `BoardingSmoothnessTests` (6 cases): camera peak 202 m/s² at 60 Hz and 204 at 240 |
| Switch and numbers | `DogfightTuning.EnableBoarding` (**off**) and `DogfightTuning.Boarding` | `BoardingIsOffUntilAPlayerRunShowsIt` |
| Party block | `Campaign/Core/PartyGuard.cs` | `tools/unity/campaign/tests/PartyGuardTests.cs` |
| Supplies | `Campaign/Core/MissionSupplies.cs` | `tools/unity/campaign/tests/MissionSuppliesTests.cs` |
| Helmet candidates | `assets/source/helmets/v1/helmets.py`, built by the helmet workshop on `art/helmets` | `tools/helmets/gate.py` (screenshot judge) |

## Part A · Boarding in the Dogfight (do this first)

1. Pull `build/together`, open the project, run the Dogfight EditMode tests. The new `Boarding*` tests must pass in the real engine as they do outside it.
2. Wire it into `DogfightEncounter`, behind `tuning.EnableBoarding`:
   - Create one `BoardingState(tuning.Boarding)` and one `BoardingCameraState`.
   - **Deploy** on one key (proposed **B**; controller: the d-pad's down) when a target is locked: `boarding.Deploy(memberId, lockedEnemy.Id, BoardingDragon.From(Flight))`. Use the party's sidekick if one exists, otherwise `"luke"`. This is a placeholder choice; the decision leaves who can board OPEN.
   - Every frame, pass the locked enemy as a `BoardingTarget` (its id, position, velocity, `RolePilot.Rotation`, alive) and a `BoardingInput` read from the **same** steering keys the dragon uses, plus **Space held** for Work and **B again** for Recall.
   - While `boarding.FollowMember`, give the dragon `FlightInput` with no steering (it holds its course), and don't fire the dragon's weapons from those keys. Write down in the receipt whether that feels right; it is an open question (DF-17).
   - When `boarding.Dismantles` goes up, resolve the enemy through its own state: `e.Combat.ApplyDamage(WeaponKind.Finisher, e.Combat.Health, ...)` or the existing kill sequence, whichever already handles a clean break-up. Don't invent a new death path.
   - Camera: after `chaseCamera.Tick(...)`, tick `boardingCamera.Tick(dt, chaseCamera, boarding, snap, ReducedMotion)` and put the game camera at `boardingCamera.Position`, `Rotation` and `FieldOfView` instead of the chase camera's. Reduced motion cuts instead of blending; that's intended.
   - Draw the member as a simple capsule with the placeholder helmet for now (no likeness), and the dismantle as the enemy's panels coming off in the existing kill-sequence effect.
   - Add `boarding.Phase`, `Progress`, `Dismantles` and `boardingCamera.Weight` to the existing telemetry line next to the wingman fields, so the autopilot and clip tool can read them.
3. Add an autopilot route in `DogfightClipPilot` that locks the first enemy, deploys, holds Work, lets the member come home, then deploys once more and recalls it halfway. That's the clip Paul will want to see.
4. Measure, with `EnableBoarding` on, against the master list:
   - **DF-16:** the run completes in the player; frame pacing still meets DF-01 (no frame over 33 ms in the minute). Record p95 and the worst frame.
   - **DF-15 in the engine:** capture `boardingCamera.Weight` and the camera position per frame for the run at 60 fps and at an uncapped rate; the peak acceleration must not grow with frame rate, as in `BoardingSmoothnessTests`.
   - Watch for: the member clipping through the hatch, the camera passing through the dragon's wing on the way back, the enemy turning so hard the member slides off its back.
5. Fix inside the tuning (`DogfightTuning.Boarding`) or the adapter. Change `BoardingState` only with a failing test added first in `BoardingStateTests`, and run `dotnet test tools/unity/dogfight-statetest` after.
6. Leave `EnableBoarding` **off** in the committed tuning unless the run, the frame times and the 60 fps clip all look right. If they do, switch it on, give the build a new code word with one What's new line ("Dogfight: press B to send Luke out to board the locked enemy, hold Space to take it apart, B to call him back"), and record the clip with [prompt 13](13-build-clip-on-the-lenovo.md).

## Part B · Mommy's party block in Luke's Arena

1. In the arena harness (`Traversal/Core/ArenaSession.cs`), give each hero a block press, and route enemy hits through one `PartyGuard` built from the session's party. Maria's press draws one dome around everyone it covers (`guard.Shielded()`); anyone else's draws a small shield on themselves.
2. Keep "nobody is hurt": a hit that gets through is the existing soft bonk, nothing more.
3. Check at 30, 60 and 240 fps that the dome appears on the press frame and lasts 0.6 s (PB-02), and that it reads from the arena camera. Write it in the receipt with a screenshot.

The packing scene (SU-03) waits: it needs a design pass on where Maria packs (the front door, before the party leaves) and isn't Lenovo work yet.

## Part C · Helmets (only after Paul has seen them)

Helmets are part of the suits, which are on Paul's protected list. Do this part only when the master list's HEL-03 says Paul has picked which candidates switch on.

1. Get the picked `.glb` files from the newest green [helmet workshop](../../../.github/workflows/helmet-workshop.yml) run's `helmets` artifact. Import into `Assets/SpaceDragon/Characters/Helmets/` (create it), one prefab each.
2. Fit each to its suit's neck ring. Fold-up and fold-down in under a second; down by default in story scenes, up for flight, hazards and combat.
3. Check for clipping in the Dogfight chase view, the on-foot chase view and the arena camera.

## Part E · Luke's Arena, HALO

Code word HALO. Robots now ease into and out of their lunges, and Luke and the robots are drawn on a smooth path between fixed steps (`ArenaSimulation.EaseLunge`, `ArenaSession.SmoothShown`, both on). Nothing to wire: `ArenaGame.Present` already uses it.

1. Run the Traversal EditMode tests in the Editor; `ArenaSmoothnessTests` must pass as it does outside Unity.
2. Build Luke's Arena (`npm run unity:arena:windows`) and play the ring at the monitor's full refresh rate and at 60 (V-Sync on). Dodge an iguana lunge and stand in one. Note in the receipt whether the lunge reads as a lunge (it is about 60 ms longer than before) and whether anything looks late; the drawing is about 4 ms behind the rules.
3. If something looks wrong, set either switch to false in a development build and say which one fixed it. Don't change the numbers.

## Receipt

Write `docs/reports/2026-12-27-boarding/README.md` on `lenovo/results` with the build commit, code word if any, the numbers from Part A step 4 and Part B step 3, what looked wrong, and the clip link. Say in one line whether there's something new for Paul to play.

## Don't

- Don't start a cloud build for any of this. One Lenovo build covers it.
- Don't add XR packages, new paid assets or any likeness.
- Don't let a boarding run end in anything but the member back aboard, and don't add a fail state anywhere.
- Don't touch live spelling (SD-041) or pause it while a member is out.
