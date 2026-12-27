# Dogfight · Verify the recording separately from the timed encounter

December 25, 2026 · SD-148 / SD-095 · [Test environments](../../../TEST_ENVIRONMENTS.md) · [Capture instructions](../../../tools/phase0/README.md)

## IMPLEMENTED

On the helper branch, a failed action check now stops the [player launcher](../../../tools/phase0/player.mjs) before encoding. It keeps the diagnostic evidence. The old Dogfight exemption let a recording with zero hits reach the encoder even though the hits check failed.

The [portable helper](../../../tools/phase0/next.mjs) also supports the existing integration launcher. It checks the single new recording folder created by this invocation. It verifies the recording mode, build identity against the timing run, player errors, action counters and end of the encounter. The integration launcher may already have written a movie when the helper flags it. Existing movies remain untouched and unverified. A later plan never proves a prior take passed.

## VERIFIED

Linux, Node 24.24.0. All inputs synthetic. Tested this change against [9280af8](https://github.com/paulmalmquist/space_dragon/tree/9280af813d033ae62a26647d42d71bbb5aa8115a).

- An isolated run of the launcher function with simulated process, storage and encoder calls produced one diagnostic write on both versions. With hits at zero, encoder calls fell from one to zero. With all eight counters positive, both versions called the encoder once.
- `node --test tests/phase0-*.test.mjs` passed 42 of 42, including the original 40. Each of the eight counters was set to zero in turn. The new checks also cover missing results and engine errors.
- All 14 resume tests passed with the exact [integration d51f877](https://github.com/paulmalmquist/space_dragon/tree/d51f8770eba5b2c101d60ae87ea249e021400772) copies of player, measure and media loaded from a separate working directory. A passing timing run and an older successful recording could not supply the new film's missing hit. A wrong player, timing-only run, missing final marker, no fresh take and multiple fresh takes were rejected.

## REVIEWED

No human review or signoff. No recordings were collected.

## NOT TESTED

Windows, Unity, native captures, physical controls, frame times, visual quality, WebGPU, WebGL2 and family play. No change to the game, its audio, the integration launcher or any protected branch.

## Tracking updates

Keep the native checks open. Next run First Contact through both reloads with Unity 6000.6.7f1 on the prepared Windows checkout. When Dogfight runs, retain separate timing and film evidence on that machine.
