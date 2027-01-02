# FLIGHTLINE · Oscar’s cockpit missile ripple

**January 2, 2027 · IMPLEMENTED · Base `5a041e3d`**

Follow-up missiles now use the aim, enemy positions and obstruction checks from the current flight step. Previously, the automatic follow-up ran before flight simulation, while the confirmed lock and sight line still described the preceding frame. A quick turn or a contact moving behind a rock could spend the charge on that old observation. The queue now drops an invalid contact before acquiring the next one. An automatic shot requires the exact queued contact and a fresh confirmed lock after simulation. Manual launch still gets first use of the frame. Opening the repair selector cancels the remaining ripple.

The cockpit launcher panel displays **NEXT 2** (or the applicable tag number) in the existing status field. It uses the same live tag numbering as the target list.

| Check | Result |
| --- | --- |
| Baseline reproduction | VERIFIED in managed code. With the preceding lock still in grace after aim was lost, the old follow-up rule returned true. The focused regression failed on the base rule and passed with the fix. |
| Dogfight state suite | VERIFIED in managed code. 739 passed, including the grace-window case and a skipped contact whose old lock must not fire the next shot. |
| Dogfight runtime compile | VERIFIED against reference assemblies. Zero warnings and errors. |
| Player assembly checks | VERIFIED outside Unity. The clean reference-assembly player and the intentional compiler regressions passed. |
| Build notes and repository checks | VERIFIED. 29 build-stamp tests passed. Foundation checks and approved reference inventory passed. The repository suite ran 135 tests with one LFS-dependent skip. |
| Native Unity and visual evidence | NOT TESTED. No Unity Editor was available in the cloud workspace. In the next eligible Windows build, the cockpit route should cover a clear two-contact ripple, steering away as the second lock confirms, a rock crossing the line of sight, and the NEXT indicator at 320 × 180. |

**Tracking updates.** Queue the cockpit route in the [quality loop](../../plans/quality-loop.md#waiting-for-next-cloud-build). The HUD change uses its existing instruments, with no additional view motion or input polling. Roll back by reverting the integration merge.
