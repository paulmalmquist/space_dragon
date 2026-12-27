# Space Dragon

**[Watch Unity gameplay by scene](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips)** · [Identify a test build](REVIEW_ENVIRONMENTS.md#which-version-should-i-open). On Windows use [Play Space Dragon.cmd](Play%20Space%20Dragon.cmd) to start Story. For a Dogfight diagnostic, add `-All`, choose **4** and check the displayed revision. The web development menu opens the older Three.js and Babylon.js labs.

Story opens **The Hum**. After bedtime, Play continues on the saved Space Blocks map on Day 2. [Watch the three recorded routes](docs/reports/2026-12-27-cloud-films/README.md) or [build Story from main on Windows](tools/phase0/windows.md). The Passenger is still ahead.

A family of five accidentally receives rescue equipment sent with an SOS. They recover its scattered components around their familiar Florida town, assemble a giant mecha dragon, and choose to answer the call in another universe. Their supportive neighborhood cheers them on; a fictional across-the-street neighbor wants the dragon gone.

**Town Drive diagnostics · Unity and C#.** On Windows, double-click [Start Space Dragon.cmd](Start%20Space%20Dragon.cmd) in a checkout with Unity 6000.6.7f1 installed and activated. It builds the current project and opens Town Drive. Double-click [Review Space Dragon.cmd](Review%20Space%20Dragon.cmd) to run the [17-view review](docs/reports/2026-12-19-native-immersion.md). For four MP4 clips from that player, use [Record Space Dragon.cmd](Record%20Space%20Dragon.cmd). The [home to Home Depot guide](docs/reports/2026-12-18-unity-journey.md) covers controls, first setup, checks and what remains unverified.

**Babylon.js reference opening** · [First Contact](docs/reports/2026-12-18-first-contact.md) connects the computer, backyard, five suits, dragon scan and return to the town map. The practice space keeps its own save. Art, voices and room dimensions remain provisional. The physical Lenovo playtest and live deployment are pending.

## Play the Relay Run browser reference

From a checkout with the public Git LFS assets and Node 24, run `npm ci` and `npm start`. Choose **Relay Run** on the home page, or open `/space-dragon/relay/` on the local server. For a portable file, run `npm run relay:offline` and open `artifacts/relay/Space-Dragon-Relay-Run.html` in a WebGL browser.

Hold W or push the left stick up to follow the signal. Hold Shift or a trigger to sprint and tap Space or Cross/A to swing under a bridge. Walk into the luminous arrows to climb. After boarding, steer with A/D and rise or dive with W/S. Missing rings is safe. The [run report](docs/reports/2026-12-17-relay-run.md) includes Unity commands and the verification boundary.

**Planned game location:** `paulmalmquist.com/space-dragon`. The existing homepage must remain intact. This is a target route, not a claim that the game is live.

## Start here

[Review environments and cleanup checklist](REVIEW_ENVIRONMENTS.md) · [Production order](ORDER_OF_OPERATIONS.md) · [Home and neighborhood assets](ASSET_CHECKLIST.md)

- **[Order of operations](ORDER_OF_OPERATIONS.md)** — the next playable milestone, 16 production priorities and a working board for all 25 off-Earth missions. Send ideas in any order and we’ll fit them into the plan.
- **[Asset checklist](ASSET_CHECKLIST.md)** — follow a video, sketch or idea through modeling, visual review and a playable check. Start with the house and neighborhood.
- **Give us an idea:** say it in chat, paste it into [the idea inbox](ideas/INBOX.md), or use the local notebook. Unfinished thoughts and changes of mind are welcome. Agents keep the plan and technical details organized; [here is how](ideas/README.md).
- **Browser comparison and Idea notebook** · Run `npm start` or `"Start Space Dragon.cmd" --browser` from Command Prompt. The notebook saves to this repo.
- **See where things stand:** [current status](docs/project/STATUS.md), [vision](docs/project/VISION.md), and [roadmap](docs/project/ROADMAP.md).
- **For agents:** read [AGENTS.md](AGENTS.md) before making changes. Track ideas in [the ledger](docs/project/IDEA_LEDGER.md).
- **For setup/art work:** [toolchain](docs/TOOLCHAIN.md), [repo inventory](docs/REPO_INVENTORY.md), [asset pipeline](docs/ASSET_PIPELINE.md), and [local development](docs/DEVELOPMENT.md).
- **Bring in a Seele export:** use [seeles-assets](seeles-assets/README.md). Drop downloads in its local `incoming/` folder; agents inspect them, decide whether importing or refactoring is easier, and continue in the existing asset workflow. Raw downloads are ignored by Git.

The game starts at [http://127.0.0.1:5173/space-dragon/](http://127.0.0.1:5173/space-dragon/). You can also run `npm start` from a terminal.

**PlayStation controller (development input):** connect a PS5 DualSense or PS4 DualShock by USB/Bluetooth and press Cross to wake it for the browser. The standard Gamepad API adapter supports First Contact, walking and Town Drive; see [the input decision](docs/decisions/2026-10-30-playstation-controller.md) for controls and test scope. Dogfight retains its keyboard/mouse controls. Physical PlayStation hardware remains **NOT TESTED**. Ideas saved in the notebook wait for the next agent session; no agent runs automatically.

Open that address in **Chrome on this Lenovo laptop** and choose **Walk around**. Use **WASD/arrows** to walk, **Space/Enter** to interact nearby, **mouse drag or Q/E** to turn the camera, **R** to recenter, and **Escape** to pause. Visit the computer, walk through the doorway to the pod, and find the practice module. Your place and pickup save separately from the story.

For **First Contact**, choose **Start with sound** or **Play quietly**. Press **Space** to watch the launch. Hold **W** through the patio doorway, open the pod with **Space** and advance through the suits. Choose the diamond with **Right** and scan with **Space**. Hold **W** back to the computer. Use the on-screen walk control or advance a walking section with one press. **H** repeats speech and **F1** offers help. See the [family playtest](docs/PLAYTEST_FIRST_CONTACT.md) and [walkthrough cues](docs/REFERENCE_HOME_VIDEO.md).

## Story and references

- [Railway Game Support context](docs/context/RAILWAY_GAME_SUPPORT.md) — consolidated decisions, source map, reading-game goals, photo references, and remaining work from the planning chat.
- [Family photo references](assets/reference/family/README.md) — 18 verified photos, a local gallery, and the reference manifest for Blender character design.

- [Prologue & Act I — Build the Dragon](docs/story/ACT_I_BUILD_THE_DRAGON.md) — current origin and opening-story baseline, scene treatment, proposed town retrievals, and the transition to answering the SOS. This takes precedence over conflicting opening assumptions in the initial specification.
- [Game & Technical Specification v0.1](docs/space-dragon-spec-v0.1.md) — the complete content of the initial 14-page Word specification, converted to Markdown for review and version control. Retained as the historical baseline; read the Act I update first for current story direction.
- [Implementation handoff](docs/IMPLEMENTATION_HANDOFF.md) — reading order, confirmed requirements, scope boundaries, and the evidence needed before building.
- [Blender/MCP character handoff](docs/BLENDER_CHARACTER_HANDOFF.md) — character-reference workflow, suit design, and the separately documented photo-transfer status.

## AI-assisted development

[Seele prototype intake](seeles-assets/README.md) supports building Space Dragon from several prototypes, starting with dragon dogfighting. Agents use [the integration plan](docs/engineering/PROTOTYPE_INTEGRATION.md) to inspect exports and bring selected parts into the shared game.

You can add ideas from a new chat attached to this repo. [Fresh-chat guidance](docs/project/FRESH_CHAT.md) provides a short starter; agents maintain the inbox and plan. [The current campaign](docs/story/CAMPAIGN_STRUCTURE.md) records Earth → four planets → Viera, five missions per off-Earth planet, the family's move and the three-member mission rules.

Start with [AGENTS.md](AGENTS.md), then load only the contract for the task. [CLAUDE.md](CLAUDE.md) imports the same rules; it is not a second policy.

- [Current milestone](docs/plans/CURRENT_MILESTONE.md): verified local foundation and the remaining First Contact quality work.
- [Architecture](docs/engineering/ARCHITECTURE.md), [interactions](docs/gameplay/INTERACTION_CONTRACTS.md), and [learning rules](docs/learning/LEARNING_RULES.md): implementation boundaries and remaining integration requirements.
- [Quality gates](docs/engineering/QUALITY_GATES.md) and [receipt template](docs/templates/VERIFICATION_RECEIPT.md): exact checks, honest status and review/release separation.

Three canonical skills live in `.agents/skills/`, with generated Claude mirrors: `sd-build-feature`, `sd-blender-asset`, and `sd-playtest`. No assistant permissions or MCP configuration are changed.

```sh
python3 tools/check_foundation.py
python3 -m unittest discover -s tests -p 'test_*.py' -v
python3 tools/verify_family_references.py
```

After changing a canonical skill, run `python3 tools/check_foundation.py --sync-skills`. Python 3.10+ is sufficient; Windows users can use `python` or `py -3`. [Foundation CI](.github/workflows/foundation.yml) runs these checks without deployment. [Policy regression cases](tests/agent_policy_cases.json) require separate real-agent evaluation; validating their structure is not proof that an assistant passed them.

The [Unity checks](docs/reports/2026-12-18-unity-journey.md) exercise C# directly. Browser comparison checks run separately with `npm run check`. Python supports validation and Blender automation. The [earlier browser architecture](docs/decisions/2026-10-29-first-contact-v2.md) documents the original prototype.

## The family

| Character | Established suit or specialty |
| --- | --- |
| Paul | Iron Man-inspired armor |
| Luke | Iron Spider-inspired suit |
| Maria | Healer; purple suit |
| Luna | Pink suit; goo that makes enemies slip |
| Lyla | Gathering and storing information; suit color still open |

The first backyard arrival supplies the suits. Detailed powers, additional colors, working villain names, and exact mission mechanics remain proposals unless explicitly approved.

## The experience

**Prologue / Act I:** begin at the living-room computer, discover the backyard arrival, acquire the suits, retrieve components around town, reconstruct the SOS, and assemble the dragon. Earth was the closest planet in range; the equipment was sent deliberately but reached this family accidentally. The family did not invent the dragon and was not selected in advance.

**Act II direction:** choose to answer the SOS and travel to its source in another universe. The sender, emergency, and crossing mechanics remain open. Light-speed exploration remains part of the wider game, not an explanation by itself for crossing universes.

Town adventures mix supported early-learning interactions, exploration, racing, and playful combat. Florida-themed antagonists include iguanas and alligators, with other enemy ideas reserved for later missions.

The bookmarked **Line Leader** system allows the family to leave the dragon together or in smaller groups. The player controls one person at a time; everyone else in that party follows automatically. This is a future single-player party mechanic, not an approved multiplayer feature.

## Delivery planning

Story chronology and implementation order are separate. The original specification's flight-first **Launch Day** loop is not the current story opening. It can still serve as a separately labeled technical prototype.

The October 29 setup request authorizes the local foundation described in [the implementation decision](docs/decisions/2026-10-29-local-foundation.md). It starts with the computer, signal, backyard pod, one guided interaction, and a local checkpoint. Website integration remains pending identification of the actual host source and deployment. The broader Act I town retrieval and return-home payoff remain later work.

Uploading documentation does not start implementation or deployment. Preserve confirmed, proposed, bookmarked, and open decision labels.

## Public repository and source assets

Public documentation alone does not authorize publishing family photos, likeness assets, voices, private addresses, precise school details, identifying neighbor details, or credentials. The supplied 18-photo collection is now imported under `assets/reference/family/`; its narrow publication approval and import receipt are recorded in [the publication decision](docs/decisions/2026-10-28-family-photo-references.md). The Blender handoff describes how to use these references. Use fictionalized school and workplace environments.

## Document provenance

The full specification was imported from `Space_Dragon_Spec_v0_1.docx`, dated October 28, 2026. Its prose, tables, and source links are preserved in the Markdown edition. The original Word file remains in the originating planning conversation; the binary DOCX is not included in the original import.

The specification describes the evidence available when it was written. The original repository inspection established only that `main` contained a starter README; it did not audit the existing website, Vercel, Railway, devices, or assets. The later Act I narrative is a separate document rather than a silent rewrite of that historical specification.
