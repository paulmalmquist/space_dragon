# Oscar cockpit action registry

The Windows cockpit understands a bounded English command language. The same [parser](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/OscarIntent.cs) handles local speech and typed input. It accepts one request at a time. An unrecognized place, missing reference, ambiguous pair, negation or out-of-range angle cannot initiate a flight.

## Adult voice flight

**ECHO · December 30.** The [VERANDA voice panel](../story/oscar/README.md) starts a private adult flight. Windows recognizes the microphone locally. [Approved questions](../../tools/unity/oscar-convai/questions.json) include “Can you feel your wings?” and follow-ups such as “Why?” and “Tell me more.” The first question can establish context for the second. The relay reuses a temporary character session and rejects arbitrary transcripts and recording uploads. A spoken result does not change control or authorize an action. Unrecognized questions stay on the computer. F6 shows usage, voice playback and fallback counts.

## First flight

Launch the Windows player with `-oscarCockpit` for the isolated chart. Hold Left Ctrl or hold R3 until **Listening** appears, then speak and release. Tap R3 to switch views. While holding L2, press R3 to center aim. Alternatively, press `/`, type and press Enter. Use Backspace outside the text box or hold R3 and press B (Circle) to cancel. Steering, throttle, boost, roll or a break turn return the helm during delegated flight. Press F6 for the input device, microphone mute, volume and reduced motion. Hands-free requires `-oscarAdult` and explicit activation. `-noAI` disables the feature. [Private Convai setup](../story/oscar/README.md) is optional.

1. Ask “Oscar, are you scared?” Then ask “How do you do a barrel roll?” The second request should leave the ship steady.
2. Say “Can you do a barrel roll?” Watch the rotation and wait for completion.
3. Say “Set a course for Market Moon.” Ask “Where are we going?” Then say “Take us there.”
4. Say “Cancel that” during the charge. The current location should remain unchanged.
5. Say “Oscar, take us to Market Moon.” Wait for alignment, charge, transit and the orbital reveal. Check “Where are we?” and “Go back to the last planet.”

## Typed actions

These examples cover the local action vocabulary. Recognition, acceptance and completion are separate events. `OscarDirector` validates progression and busy state. The [pilot](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/OscarPilot.cs) checks the cockpit, targets, resources and flight constraints. A command never runs generated text or resolves a method by name.

| Action | Example | Meaning |
| --- | --- | --- |
| `None`, `Talk` | “Take us to an unknown world”, “Hello Oscar” | Reject invalid input or select a conversational topic. Neither moves the ship. |
| `Cancel`, `CancelJump`, `Manual` | “Wait”, “Cancel the jump”, “I've got it” | Interrupt locally. A jump cancellation needs a pending course or journey. |
| `Stop`, `Hover` | “Full stop”, “Hold position” | Brake to zero and hold. Stop can interrupt a current maneuver. |
| `TakeOff`, `Land` | “Lift off”, “Set us down” | Release the dock or approach a safe berth within 600 m. |
| `Accelerate`, `SlowDown`, `Boost` | “Speed up”, “Slow down”, “Hit the boost” | Request throttle or a burst subject to flight limits and available power. |
| `TurnLeft`, `TurnRight` | “Turn left 45 degrees”, “Turn ninety degrees right” | Positive 1–180 degrees. Omitted angle uses 45. |
| `Climb`, `Dive`, `Bank` | “Pull up”, “Dive”, “Bank left 30” | Pitch 30 degrees or bank 1–60 degrees. Bank defaults to 30 degrees right. |
| `BarrelRoll`, `Loop` | “Roll left”, “Perform a loop” | Roll uses the existing maneuver and cooldown. A loop changes pitch through a full circle. |
| `Invert`, `Level` | “Fly upside down”, “Wings level” | Invert or restore horizontal flight. |
| `Follow`, `Evade` | “Follow my target”, “Get us out of here” | Track a selection or perform an evasive break. |
| `Autopilot` | “Take the controls” | Hold heading until interrupted. “Disengage autopilot” requests `Manual`. |
| `Landmark`, `Objective` | “Fly to the beacon”, “Take us to the objective” | The local objective is the orbital beacon where a port exists. A wider mission routing graph remains open. |
| `ListDestinations`, `Location`, `Describe` | “Where can we go?”, “Where are we?”, “Tell me about Market Moon” | Query available routes, current world or an exterior description. |
| `Heading`, `Distance`, `NextSos` | “Where are we going?”, “How far away is it?”, “Who needs our help?” | Report a plotted course, estimated fold time or local beacon range, or the first available signal. |
| `Course`, `Travel`, `Jump` | “Plot a course for Market”, “Take us there”, “Enter hyperspace” | Plot only, travel to a named or referenced place, or engage the drive. Travel requires a clear sky. |
| `Home`, `Previous` | “Actually, let's go home”, “Go back” | Return to Earth or the most recent completed stop. |
| `EnterOrbit`, `ExitOrbit` | “Orbit this planet”, “Leave orbit” | Follow an orbital track or depart it. |
| `Damage`, `Repairs`, `Repair` | “Damage report”, “What can we repair?”, “Patch the hull” | Inspect systems, check supplies or initiate an available repair. Shields regenerate automatically. |
| `Threats`, `Scan`, `Identify` | “Any hostiles?”, “Scan it”, “Identify my target” | Inspect hostile count, selected contact or dock beacon. Identification requires a contact. |
| `Mission`, `Abilities` | “What's our mission?”, “What can you do?” | Ask about current objectives and commands. |

`OscarIntent` carries an enum, optional canonical destination ID, numeric amount, explanation flag and optional rejection reason. Amount represents unsigned turn degrees, signed bank degrees (left negative), roll direction (−1/+1), or repair selection (0 automatic, 1 hull, 2 engines, 3 weapons, 4 shields). “How do you…” requests set `Explain`. “Can you…” may request execution. A bare world name selects a description. “There” uses the focused stop, “previous” uses the last actual origin and “next SOS” uses the available signal. The parser accepts specific variants such as “Mark it Moon” and “Market Noon”. It never guesses a nearest match.

## Navigation and results

[OscarWorlds](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/OscarWorlds.cs) follows [campaign order](../story/CAMPAIGN_STRUCTURE.md). Local IDs are `earth`, `market-moon`, `hatchery`, `climbing-spires`, `forge-ring` and `viera`. The four middle names remain PROPOSED. Only the first distress signal is wired to the campaign here. The test chart exposes all six without changing progression. Real campaign travel respects the opening signal gate. Arrival means entering orbital space. No unfinished surface is presented as playable.

Each `OscarResult` records a request ID and typed parameters, acceptance, outcome, phase, line, failure reason when appropriate, and a simulation snapshot. A duplicate ID in the recent history returns its stored result. A started order can finish, fail or be interrupted. Departure alignment and charging leave the origin intact. The location changes on emergence into arrival, so a late interruption never fabricates a return journey. The fictional flight log retains current stop, previous stop and seen flags separately from story progression. Outside flight, the provider can only return dialogue and optional audio.

See [parser tests](../../unity/SpaceDragon/Assets/SpaceDragon/Tests/EditMode/Dogfight/OscarIntentTests.cs) and [director tests](../../unity/SpaceDragon/Assets/SpaceDragon/Tests/EditMode/Dogfight/OscarCoreTests.cs). These exercise deterministic requests. Operating-system speech recognition and a live provider need separate verification.
