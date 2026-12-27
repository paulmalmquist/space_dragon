# 2. Toy box one: the story's three big ideas

**Retired December 27 (master list D13):** done. Don't run this prompt. Kept in place as history, because the generated checklist links some of these files.

**Run this in the cloud.** Branch: `test/toybox-1`. The [shared rules](README.md#rules-every-prompt-shares) apply.

## The goal

Three tiny games, two or three minutes each, that let Paul's kids (a five-year-old and three-year-old twins) show us whether the story's biggest ideas work in their hands. What we learn is the point. The code gets thrown away.

**These aren't the game.** Unity owns that (SD-110). Paul sending you this is his OK for browser toys, a microphone test and shared controls in the toys only. Nothing here gets ported.

## Read first

- [The plan](../STORY_AND_LEVEL_TESTS.md), sections 2 and 4.
- The [learning rules](../../learning/LEARNING_RULES.md), for how help works.
- `src/game/gamepad.ts` for controllers, and `tools/build-relay-offline.mjs` on the integration branch for building one offline file.

## The toys

Each has two versions, A and B, and a grown-up picks which.

**Hold My Hand.** A big figure with a light and a small one, walking home in the dark.

1. Near each other, the button takes a hand, and the light grows.
2. There's a gap only the small one fits through. Letting go means "Go!" For three seconds there's nothing to see. Then a light comes on, on the other side.
3. The small one carries a lantern and wobbles, twice. Leave them alone, and they steady themselves and beam. Grab it, and that's fine too: you carry on together, and they ask to try again.
4. The small one sails away, and the same button waves. Nothing says when to stop. If you're still waving after the boat is out of sight, a tiny light blinks back.

- *A:* keep the button down to hold hands. *B:* press once to take a hand, and again to let go.
- *The question:* do they take a hand without being told, and do they keep waving?

**Let Me Do That For You.** A little street of six stalls, grey and silent. Fix one with a simple action, and it plays its own sound from then on.

- After two, a polite gold helper offers. Step back and it does the job perfectly, but that stall stays gold and makes no sound.
- At the end you walk the street and hear its song, with holes where the helper's stalls are. You can redo any stall at any time.
- Never scold: no score, no sad face, no "you should have."
- *A:* you only hear the holes at the end. *B:* the color drains the moment the helper touches it.
- *The question:* does anyone go back and fix one without being told? Does anyone feel told off?

**Loud, Then Quiet.** A grey place that noise paints with color. Then one long gold note swells the louder you get, and the only thing that breaks it is the whole room going silent together for five seconds.

- *A:* the computer's microphone. *B:* one big button, held to be loud and let go to be quiet.
- The microphone only measures how loud the room is. The sound is never recorded, saved or sent. It's off until a grown-up turns it on. A picture shows the sound arriving, so kids can see where to yell. If the browser won't allow it, switch to B without a fuss.
- *The question:* does the room really go quiet, and who works it out?

## Couch notes

A small strip for the grown-up, out of the kids' way. Tap *laughed*, *confused*, *asked a question*, *wanted help* or *wandered off* as it happens, then *Again?* yes or no. Notes stay in that browser, with no names, and one button copies them as text.

## Done looks like

- One HTML file with all three toys that opens with a double-click and no internet, plus `Play Toys.cmd` for the Lenovo.
- It works by keyboard, controller and touch, with nothing to read. Big targets, one control at a time, an answer to every press, and no way to lose or get stuck.
- It looks and sounds charming enough for a kid to give it a real chance. Simple shapes are fine.
- Everything lives in `toys/` with its own build. A test proves that nothing from `toys/` ends up in `dist/`.

## Check it

- Play every version from start to finish by script, with each kind of input. Then let random input run for ten minutes. Nothing sticks.
- Film each toy and watch it with the sound off. Could a three-year-old tell what to do next? If not, fix that before anything else.
- Prove that no sound leaves the loudness meter: check the code, the network and the browser's storage.
