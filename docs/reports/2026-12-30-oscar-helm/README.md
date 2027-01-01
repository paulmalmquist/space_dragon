# Oscar’s cockpit controls

**TRANSMIT · December 30, 2026 · SD-197 · IMPLEMENTED**

Tap R3 to switch views. In Oscar’s Windows cockpit, hold R3 for about a quarter second until Listening appears, speak, then release. R3 plus B or Circle cancels the order. Steering stays live through the chord, and holding the cancel button after releasing R3 cannot trigger a break turn. L2 plus R3 still centers the aim. A manual roll releases Oscar’s flight control before the native maneuver starts and shows who has the helm in the cockpit.

## Evidence

Base `d38918d5677aa8af30908685809f3020e20eadcc`. On the baseline, a managed controller sample reproduced an immediate R3 seat-switch signal and a held break signal from the cancel chord. The candidate exercises both release orders, 30/60/144 Hz tap and hold timing, steering during talk/cancel, zoom centering, entry from chase, and interruptions from a menu, view switch or pause.

| Check | Result |
| --- | --- |
| Dogfight state tests | VERIFIED, 709 passed, including seven new controller cases. |
| Dogfight reference compilation | VERIFIED, zero warnings and errors. |
| WebGL and Windows player assembly check | VERIFIED with the repository’s reference assemblies, including its deliberate failure probes. Baseline compilation exposed the Windows title shortcut’s missing F8 member in the checked-in Input System test stub. The candidate adds that member. |
| Adjacent state and repository checks | VERIFIED, 143 campaign cases, 29 build-stamp cases, 10 offline Oscar relay cases and 134 Python repository cases passed. One Python case skipped with LFS geometry absent. Foundation and reference inventory checks passed. |
| Retained web prototype | VERIFIED, TypeScript and static build passed. Node suite reported 558 passed and four skipped after restoring the required LFS models. |
| Unity Editor, Windows player and physical controller/mic | NOT TESTED. No Editor or current player in this workspace. The next native check is a Market Moon charge in Dogfight with an R3 tap, voice hold, R3+B cancel, and a manual roll before departure. Confirm the result subtitle and that the origin stays Earth. |

The change uses the existing settings, cockpit and audio assets. A revert of the integration merge restores the prior input behavior. The quality loop queues TRANSMIT for the next eligible Windows build.
