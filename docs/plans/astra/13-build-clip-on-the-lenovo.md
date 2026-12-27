# 13. A before-and-after clip for each build

**Run this on the Lenovo, in the Codex app, with Local selected, after every Dogfight rebuild** (from prompt 1, 11 or 12, in the same thread). Checkout: `C:\Projects\sd-phase0`, at the commit the player was built from. The [shared rules](README.md#rules-every-prompt-shares) and [the quality loop](../quality-loop.md#the-before-and-after-clip) apply. How it works: [tools/clip](../../../tools/clip/README.md).

## The goal

Paul said yes on December 26 to a 30-second clip for each build: the game flies the same recorded path on the old build and the new one, and the two videos go side by side, labeled with each build's code word and commit. He watches the difference instead of hunting for it.

## First, check where you are

If this isn't Windows with a Dogfight player at `unity/SpaceDragon/Builds/DogfightWindows/SpaceDragonDogfight.exe`, or the checkout has no `tools/clip/clip.mjs`, stop and say so in one line. Close every other game and Unity Editor first. The film takes the game's sound mix, so nothing else should be playing.

## Do it in this order

1. **Optional: a share folder.** Look for a Google Drive or OneDrive folder on this laptop that is already signed in, such as `G:\My Drive` or `%USERPROFILE%\OneDrive`. If there is one, use a `Space Dragon clips` folder inside it: `$env:SPACE_DRAGON_CLIP_SHARE = '<that folder>'`. Don't sign in to anything or install anything for this. If there's none, leave it unset and say so in the result.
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
   $env:SPACE_DRAGON_CLIP_COMMIT = '<the full 40-character commit it was built from, from its run or receipt>'
   node tools/clip/clip.mjs film
   Remove-Item Env:SPACE_DRAGON_DOGFIGHT_EXE, Env:SPACE_DRAGON_CLIP_ROUTE, Env:SPACE_DRAGON_CLIP_COMMIT
   node tools/clip/clip.mjs list
   node tools/clip/clip.mjs compare artifacts/clips/<before folder> artifacts/clips/<new folder>
   ```
   Say in the result that this first pair only roughly lines up. From the next build on, both halves fly the same path.
4. **Watch the side by side yourself** before telling anyone about it. Reject it if a half is black, frozen or the wrong scene, if the labels are wrong, or if anything private is in view.
5. **Put it on GitHub.** Paul said on December 26, when asked whether clips could go on the public repo: "Don't care about privacy here". Use the `lenovo/results` worktree from prompt 1. If there isn't one: `git fetch origin lenovo/results` and `git worktree add ..\sd-results lenovo/results`. Pull it, then from this checkout:
   ```powershell
   node tools/clip/clip.mjs publish ..\sd-results
   ```
   It copies the newest side by side and its animated preview into `docs/reports/clips/<date>-<old>-to-<new>/` and rewrites the list in `docs/reports/clips/README.md`. If `compare` said there's no preview, install nothing: say so in the result, and the list shows the link only. In the worktree, add only that folder and the README, commit and push. Check with `git lfs ls-files` that the video went in as LFS, as `.gitattributes` says for every `.mp4`. The preview stays a normal file.
6. **Push a short line to `lenovo/results`** with the two code words and commits, the clip's link that `publish` printed, and the restarts from each `clip.json`. The page Paul opens on his phone is https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips.

## Done means

A side by side for this build is on `lenovo/results` under `docs/reports/clips`, listed in its README, with a line about it. NOT TESTED until this runs: the clip pilot inside a real player.
