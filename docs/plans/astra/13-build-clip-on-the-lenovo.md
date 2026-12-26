# 13. A before-and-after clip for each build

**Run this on the Lenovo, in the Codex app, with Local selected, after every Dogfight rebuild** (from prompt 1, 11 or 12, in the same thread). Checkout: `C:\Projects\sd-phase0`, at the commit the player was built from. The [shared rules](README.md#rules-every-prompt-shares) and [the quality loop](../quality-loop.md#the-before-and-after-clip) apply. How it works: [tools/clip](../../../tools/clip/README.md).

## The goal

Paul said yes on December 26 to a 30-second clip for each build: the game flies the same recorded path on the old build and the new one, and the two videos go side by side, labeled with each build's code word and commit. He watches the difference instead of hunting for it.

## First, check where you are

If this isn't Windows with a Dogfight player at `unity/SpaceDragon/Builds/DogfightWindows/SpaceDragonDogfight.exe`, or the checkout has no `tools/clip/clip.mjs`, stop and say so in one line. Close every other game and Unity Editor first. The film takes the game's sound mix, so nothing else should be playing.

## Do it in this order

1. **Find a share folder.** Look for a Google Drive or OneDrive folder on this laptop that is already signed in, such as `G:\My Drive` or `%USERPROFILE%\OneDrive`. If there is one, use a `Space Dragon clips` folder inside it: `$env:SPACE_DRAGON_CLIP_SHARE = '<that folder>'`. Don't sign in to anything or install anything for this. If there's none, leave it unset and say so in the result.
2. **Make the clip.**
   ```powershell
   node tools/clip/clip.mjs both
   ```
   It films the built player, keeps the clip in `artifacts/clips`, and when an earlier clip of the same flight is there, makes the side by side and copies it to the share folder.
3. **The first time only,** there is no earlier clip, because players built before this change can't fly the clip path. If the previous Dogfight player is still in `Space Dragon players` beside the checkout (from `next.mjs --fresh`), film it as the "before" with the older autopilot, then compare:
   ```powershell
   $env:SPACE_DRAGON_DOGFIGHT_EXE = '<that folder>\DogfightWindows\SpaceDragonDogfight.exe'
   $env:SPACE_DRAGON_CLIP_ROUTE = 'dogfight'
   # Players built before the code word stamp have no build-code-word.json beside them. Name their commit:
   $env:SPACE_DRAGON_CLIP_COMMIT = '<the commit it was built from, from its run or receipt>'
   node tools/clip/clip.mjs film
   Remove-Item Env:SPACE_DRAGON_DOGFIGHT_EXE, Env:SPACE_DRAGON_CLIP_ROUTE, Env:SPACE_DRAGON_CLIP_COMMIT
   node tools/clip/clip.mjs list
   node tools/clip/clip.mjs compare artifacts/clips/<before folder> artifacts/clips/<new folder>
   ```
   Say in the result that this first pair only roughly lines up. From the next build on, both halves fly the same path.
4. **Watch the side by side yourself** before telling anyone about it. Reject it if a half is black, frozen or the wrong scene, if the labels are wrong, or if anything private is in view.
5. **Push a short line to `lenovo/results`**: the two code words and commits, the clip's file name and SHA-256 from `side-by-side.json`, where it was copied, and the restarts from each `clip.json`. **Don't commit or upload the video itself.** The repository is public, and Paul hasn't said yes to publishing clips. If his yes is later written in [the quality loop](../quality-loop.md#the-before-and-after-clip), follow what it says there.

## Done means

A side by side for this build is in the share folder, or in `artifacts/clips` with the reason there's no share folder, and its line is on `lenovo/results`. NOT TESTED until this runs: the clip pilot inside a real player.
