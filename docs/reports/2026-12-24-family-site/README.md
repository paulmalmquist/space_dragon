# The family's website is live on Railway

December 24, 2026 · SD-152 · [The decision](../../decisions/2026-12-24-cloud-not-laptop.md) · [How the site works](../../../tools/family-site/README.md)

**[space-dragon-production.up.railway.app](https://space-dragon-production.up.railway.app)** is made for any phone, tablet or computer. It plays **Little Lights**, the first toy, and shows each new 3D model beside today's.

| Check | Result | What happened |
| --- | --- | --- |
| Open it at its public address | PASS, simulated | Chrome at phone, tablet and computer sizes. Dragging a picture compares the two models, swiping still scrolls the page, and no picture is missing. |
| Open it on an iPhone and an iPad | PASS, simulated | The same files in Safari's engine, at iPhone and iPad sizes. All three games start, and their buttons fit on the screen. |
| Play the right toy | PASS | The file's fingerprint matches the one tested on `test/toybox-1`. |
| The microphone game | PASS, simulated | Nothing turns on until a grown-up agrees, and it turns off on leaving. Nothing was sent or saved. When the microphone is refused, the toy switches to the big button. |
| New models show up by themselves | PASS | A newer list on GitHub reached the page within about five minutes, with nothing done on Railway. |
| A broken, old or missing list | PASS | The page keeps the models it was built with. |
| Deploy the right version | FAIL, then fixed | Railway's "latest commit" turned out to be `main`, not this site. It was down for a few minutes, before anyone had the link. It now stays on one named commit, and a new version has to answer a health check first. The next change went through with no interruption. |
| Sleep when nobody's there | PASS | It went to sleep after about five quiet minutes. The first visit after that took a second and a half. |

## What it doesn't prove

- **Nobody has played it.** No real phone, tablet, microphone, speaker or controller was used.
- The health check has passed a good version. It hasn't been tried against a wrong one.
- The game itself isn't here. Unity's web version still needs [prompt 9](../../plans/astra/9-unity-in-the-cloud.md).

**Status:** IMPLEMENTED, and VERIFIED with simulated devices. Not REVIEWED. To take it down, delete the `space-dragon` service in Railway's Space Dragon project.
