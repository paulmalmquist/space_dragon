# Prompt 32: try a Daz Genesis 9 person in the photoscan yard, on the Lenovo

**Tracking:** SD-198 · written December 31, 2026 · the Lenovo, **Local** · start from `build/together` · **after prompt 30 (LOOKBOOK)** and only once Paul has done part A himself

**Paste:** `Read docs/plans/astra/32-daz-person-on-the-lenovo.md on build/together and do it.`

(Numbers 30 and 31 are also used by two unpushed routine patches; this one is 32 on purpose.)

Paul sent a tutorial on December 31 that brings Daz Genesis 9 people into Blender ("That's how it works in blender"). This prompt checks whether a Genesis 9 person, which has a face that can move, looks real in Unity on this machine next to the free Renderpeople scan from prompt 30. Background and costs: [the research note](../../research/2026-12-31-real-looking-assets.md#daz-genesis-9-through-blender-or-straight-to-unity). All rules from [this folder's README](README.md#rules-every-prompt-shares) hold. Code word **GENESIS**.

## A. Paul's part, before you start

These are installs, an account and licence terms, so they are Paul's. If any is missing, stop and tell him which.

1. Daz Studio installed and signed in to his Daz account, with the free **Genesis 9 Starter Essentials** in his library.
2. Optional, for route C2 only: Blender with the Diffeomorphic add-on, as in his tutorial.
3. His decision that a local test without the $50 Interactive License is fine.
4. Optional and probably better for faces: an **ActorCore** account with the six free scanned people redeemed (`https://actorcore.reallusion.com/campaigns/askNK/default.html`). Their actorSCAN people have 60 face shapes including Apple's ARKit set. If Paul has done this, download one in a Unity or FBX format into `RealSlice/Imported/People/actorcore/` and treat it like the Daz person in D and E (`-benchLabel close-six-actorcore`). If the download needs iClone or Character Creator, stop that part and say so. Nothing from Daz is shipped or committed in this prompt.

## B. Licences

Daz files stay on the Lenovo, in `unity/SpaceDragon/Assets/SpaceDragon/RealSlice/Imported/People/` (git-ignored) or outside the repo. Never commit or push them. Stills, JSON and notes go to `lenovo/results` under `docs/reports/2026-12-31-genesis/`. Run `git status` before every push.

## C. Export

1. **Route 1, Daz to Unity Bridge** (comes with Daz Studio). Load the Genesis 9 base with its starter skin, hair and a simple outfit. Export with the expression and mouth (viseme) morphs switched on, as FBX, into `RealSlice/Imported/People/daz-g9/`.
2. **Route 2, Blender** (only if part A2 is done). Import with Diffeomorphic as in the tutorial, keep the shape keys, and export FBX into `RealSlice/Imported/People/daz-g9-blender/`. Skip the Cycles skin steps; they don't carry into Unity.
3. In Unity, set each model's Rig to **Humanoid**. For each route, record the triangle count with and without hair, the texture list and sizes, how many blend shapes arrived (list the names), and anything broken (hands, eyes, hair turning white or see-through).

## D. Measure

1. With `SD_REAL_SLICE` defined as in prompt 30 C1 (don't commit it), regenerate the slice. Every person in `Imported/People/` stands on the front walk, so the Renderpeople scan from prompt 30 and the Daz person are side by side.
2. Build and run the bench as in prompt 30 C3 and C4 with `-benchLabel slice-daz`.
3. **The close-up case decides it** (Paul, December 31: "We have an LOD dynamic render so only up close would we need the heavy detail"). Distance switching can't help when all five family members and the player are near the camera at once. Leave only the Daz person in `Imported/People/` (move the others outside `Assets` for now), set `SD_SLICE_CLOSEUP=1`, and rebuild with `GenerateAndBuild`. That places six full-detail copies, **with full hair**, 2 to 4 m from a slowly circling camera. Run it with `-benchLabel close-six-daz`. Then do the same with only the Renderpeople person (`close-six-renderpeople`). If either holds 60 fps at 1080p, stop there. If not, swap the Daz hair for the lightest starter hair and run `close-six-daz-light`.
4. In the Editor's Game view at 1920×1080, take a head-and-shoulders still of each person in the yard light. Then drive three face shapes by hand on the Daz person (a smile, a blink, an "oh" mouth) and take a still of each.

## E. Report

`docs/reports/2026-12-31-genesis/README.md` on `lenovo/results`: the frame table next to prompt 30's `slice` and `slice-person` rows, the three close-up runs, the counts from C3, the stills, and three yes-or-no lines: **Does the Daz or ActorCore person look more real than the Renderpeople scan? Do its face shapes work in Unity? Do six of them up close, with full hair, hold 60 fps at 1080p (and with STP at 0.67 scale)?** Remove `SD_REAL_SLICE` when done. Nothing in the game changes.
