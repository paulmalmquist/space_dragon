# Little Lights · SD-150 · December 24

On `test/toybox-1`, double-click `toys/Play Toys.cmd` on Windows or open `toys/Little-Lights.html` locally. Pick A or B. Try “Let’s see what happens.” Give it a little time before showing the controls. A round is open-ended. The shortest scripted paths can finish well under two minutes. Leave room to linger, replay or wave.

## Scope

IMPLEMENTED in `toys/` only, plus this receipt. Browser experiments authorized by Paul. No Unity, canon, game save or shared tracking edits. Base `be1d594` combines integration `d51f877` and main `3930351`. Ledger conflict resolved on the base only, retaining all rows and SD-151 next. SHA-256 of the tested HTML is `4fa8d040e41b98691df046a50d02fc2d5d3219a05e7223c696934ab179728d35`.

- Space, a standard pad’s bottom button or touch. Use arrows, D-pad or left stick to walk the street. Step left on an offer to accept it. Touch a stall directly to redo it. Grown-up help never takes the gold deal.
- Compare taking a hand and waving without prompting, returning to fix a silent stall without feeling blamed, and finding five seconds of quiet together. Local notes only, with elapsed seconds, version and fixed labels. Copy only if you want to keep them on this computer. Private or file origins may limit persistence.
- Only the adult confirmation requests audio. The unconnected analyser supplies one loudness number. The scratch buffer is cleared, synthesized sounds have a separate path, and leaving, hiding, switching or finishing stops the stream. Denial selects B. No telemetry, remote assets or recorder. No second-seat experiment from prompt 6.

## Evidence

VERIFIED in Linux, Node 24.24.0, @napi-rs/canvas 0.1.100, ffmpeg 7.1.6. Commands from repo root.

| Check | Result | Scope |
| --- | --- | --- |
| `node toys/build.mjs` and `node toys/check.mjs .verify/check.html` (create .verify first) | PASS | Single file, restrictive CSP, no network API or recorder in bundle, analyser graph and sole notes write inspected. |
| `node toys/simulate.cjs .verify/check.html` | PASS | 18/18 full synthetic routes through the bundled handlers, including assisted and solo wobble, late blink, skipped beat and repair, interrupted hush, restart and help. Another 600 simulated seconds with random buttons and disconnects. Three simulated mic starts and stops. No simulated storage changes. The mock has no browser network stack. |
| `node toys/film.cjs` | PASS | Equivalent scratch run with ffmpeg, 960×540 at 12 fps. Inspected muted A/B frame sequences of each canvas. Arrows alone failed to model letting go. Added an animated paw and filmed the gate again. No recordings of people. |
| `node toys/isolation.mjs --self-test` | PASS | Production entry configuration and empty, clean and deliberately contaminated fixtures. |
| `npm run build` then `node toys/isolation.mjs` | PASS | 550 production files scanned. Rebuilt with toys outside the entry path, identical output fingerprint `abbd88b38dfb4af9b28abd4a93f7deb08937552fdc9ad9838e01c9699f8879d9`. |
| Open generated check HTML in headless Chromium 158.0.8127.0 | PASS | 18 routes, 600 simulated seconds, restart, disconnects and denial. Browser saw three synthetic mic starts and stops, no page errors or subrequests. |

**Follow-up on `85b8fb0`** — The initial checkout lacked production inputs and the first Chromium download failed. Recovered with a separate checkout of build inputs and a local headless Chromium package. The canopy model remained a Git LFS pointer in both local builds. This verifies isolation, with no claim about loading that asset.

For a separate Web Audio check, substitute an oscillator-backed MediaStream for `getUserMedia` in a scratch copy, then use the A button and adult enable. The track request count stayed zero until enable. A tone turned the scene gold. Turning the gain to zero produced the bloom and ended the track. The only observed input connection was source to analyser. Playwright and Chromium network and DOM storage events showed only the initial file open, no attempted remote requests and zero storage mutations. Local and session storage, cookies, IndexedDB and Cache Storage were empty. No notes were entered during these runs.

NOT TESTED with a physical microphone, real permission prompts, speakers, clipboard, Lenovo launcher, physical controller or touchscreen. Age suitability and human play remain open. No human REVIEWED status, release approval or deployment. Remove the isolated folder to roll back.

## Tracking updates

Record SD-150 toy one as ready for adult device checks. Keep the three proposals open until family feedback. Leave observations on the family computer.
