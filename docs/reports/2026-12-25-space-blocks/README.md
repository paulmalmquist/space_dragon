# Space Blocks · Return the held block · 25 December 2026

[FirstContact-5](../../../TEST_ENVIRONMENTS.md#native-routes) · [Existing challenge](../../story/scripts/A1-04-M1_SPACE_BLOCKS.md) · [Regression cases](../../../unity/SpaceDragon/Assets/SpaceDragon/Tests/EditMode/ContactBlocksTests.cs)

**Reproduce** · Select the circle, then click the triangle outline. At [c4271d8](https://github.com/paulmalmquist/space_dragon/tree/c4271d853b3f895e050ebbc038443df8e560fba8), the triangle moved down behind the star tile. Directional confirmation moved the circle but still crossed into the outline row. A quick correction could leave the retry prompt showing. The parent revision above is the rollback point for the change in this commit on `build/keep-building`.

**Change** · Capture the block ID before resolving the outline. Keep the return inside its own tile and stop it when a new selection or fit takes over. Preserve the 0.48 second duration, reduced motion, hints, puzzle rules and checkpoint format.

## Results outside Unity

The same .NET 8 harness ran against both revisions. It executed the production board and panel, the puzzle portion of the draw method and the confirmation and feedback methods with synthetic clicks, directional selections and stand-ins for GUI calls, sounds and storage. Each row covers four blocks by four outlines, including four matches. The last column counts stale retry prompts after correcting a miss 90 ms later.

| Route and input | Correct returns before → after | Return crossed rows before → after | Stale prompts before → after |
| --- | ---: | ---: | ---: |
| Classroom, pointer | 0 → 12 | 12 → 0 | 12 → 0 |
| Classroom, directional | 12 → 12 | 12 → 0 | 12 → 0 |
| Archive, pointer | 0 → 12 | 12 → 0 | 12 → 0 |
| Archive, directional | 12 → 12 | 12 → 0 | 12 → 0 |

All 64 state checks passed on both versions. Each miss left the placement count alone, kept help with the selected block and triggered no match sound. With Less motion on, all four block positions stayed fixed. A second probe completed the state transitions and checkpoint round trips after 24 mismatches. Each ended with one pod reward, one installation and one SOS note. Archive fits left story progress unchanged.

The matched 1280 × 720 panel reconstruction used recorded drawing rectangles and identical masks for all ten icons. Initial displacement changed from 84.92 px on the triangle to 13.01 px on the circle. Browser text and buttons approximate the Unity skin.

- `dotnet test tools/unity/contact-statetest -c Release` passed 68 cases including the two new pairing tests. Town Drive 92, traversal 64, Dogfight 281 and Launch 8 also passed. Total 513, zero skipped. Traversal and Town Drive parity passed 35,996 and 161,426 assertions.
- First Contact reference compilation checked 32 C# sources for each of the Windows and WebGL defines, with zero warnings and errors. `npm run test:unit` passed 481 tests, including the route assignment. The board covers 2,975 files and 192 checks.

**Open** · No Editor, native input, actual audio, player save, frame timing or live rendering was tested. Keep the first Windows run on integration through two First Contact reloads. On a build containing this change, repeat the pairing with mouse and keyboard, correct immediately, then repeat with Less motion and in Archive. Keep FirstContact-5 open until that evidence exists.
