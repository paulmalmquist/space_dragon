# Subsystem targeting and weak-spot sabotage (SD-182)

**Date:** December 28, 2026 · **Status:** CONFIRMED direction (Paul's words below); treatment PROPOSED · **Design:** [SUBSYSTEM_TARGETING.md](../gameplay/SUBSYSTEM_TARGETING.md)

## Paul's words

- "To justify the mechanic of getting out of the dragon to fly as a person, certain boss fights in the air require a weak spot sabotage that the dragons artillery can't handle. You sabotage it and then target it. Work on the more specific targeting system on a larger craft like starfield"
- "Need tight animation on the family member flying onto the craft and sabotaging … Luna is good for these but all family members have their own ways"
- "This can also be used on particularly agile smaller crafts and you can lock on and sort of pull towards them as a flyer, then board and destroy in one sabotage"

## What it settles

- Boarding (SD-164) has a reason in air boss fights: an armoured weak spot only a family member can open.
- The order is sabotage, then target. The dragon's weapons glance off the weak spot until it is opened.
- Targeting on large craft picks out parts (shields, turrets, engine, weak spot), with lock-on. Nothing is named after another game.
- Luna is especially good at sabotage (quickest); every member has a way of their own.
- Agile small craft: the flyer is pulled in once locked on, and one sabotage destroys it.

## PROPOSED, Paul can change

The lab craft's parts and numbers, the 12 s open window, the keys (`[`, `]`, wheel, B), the five beats and their timings, and four of the five ways (Luke's lines, Paul's pry, Maria's wedge, Lyla's latch). Lyla's scan marks the parts, from P12. Turrets hold fire while a member is outside, so nobody is hurt.

## Scope

Built outside Unity and switched off (`EnableLargeCraft`, `EnableAgilePull`, `-largeCraft`). No level, boss or story beat is added; which fights use it waits on the story. Fighters board exactly as before with the pull off. Supersedes nothing.
