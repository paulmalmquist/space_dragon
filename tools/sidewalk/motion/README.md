# SIDEWALK motion

The player samples the fitted [SD-200 walk](../people/README.md) and combines it with the motion signals below. The data used in this project was obtained from [mocap.cs.cmu.edu](https://mocap.cs.cmu.edu/). The database was created with funding from NSF EIA-0196217.

## Capture and fitting

Use the MotionBuilder BVH conversion in [una-dinosauria/cmu-mocap](https://github.com/una-dinosauria/cmu-mocap/tree/master/data). The source directory has the three-digit subject number. Copy the seven listed BVHs to the same private folder. The converter checks their SHA-256 digests. The walk is already baked into each local SDC1 file.

| Take | Use |
| --- | --- |
| 08_03 | Two fitted walk strides, including the swinging arms and hands |
| 09_01, 16_35 | Run and jog. Sample arm directions, ankle travel and pitch, trunk movement and vertical weight changes by stride phase. Both clips start at left foot contact after alignment. |
| 111_28 | Standing weight shifts and small changes in trunk orientation |
| 104_06, 16_08 | Weight transfer at launch and trunk response while slowing |
| 16_43 | Lean, twist and pelvis height through a turn. Mirror by turn direction. |
| 113_19 | Stair ascent and descent. Apply the lift and torso curves to a single curb crossing. |

The source performers are adults. The clips guide a continuous solver on the smaller skeletons. Starts, braking, turning and curb approaches are blended adaptations that respond to the controls. They are not full-body replays of those trials. The follower tracks a point behind and beside the leader, choosing the nearer clear side on reversals. Switching hands control to the other child in place. The approach to the curb slows both children. Foot placement uses the review path's ground model. No changes to traffic, colliders or route data.

## Local checks

From the repository root, set `$private` to the private staging folder outside the repository. Use NumPy and SciPy for conversion and .NET 10 for the arithmetic check. Keep the source BVHs, fitted streams, player, images and video local.

```powershell
python -B tools/sidewalk/motion/capture.py "$private/motion" "$private/motion/gaits.bin"
# After staging the Windows review player
$streams = "$HOME/Downloads/Space Dragon SIDEWALK/Play/SpaceDragonStory_Data/StreamingAssets"
dotnet run -c Release --project tools/sidewalk/motion/checks --artifacts-path "$private/motion/check" -- "$streams"
```

The 58,980-byte SDG1 file has SHA-256 `19ef3e362d231154191d21cb2916d6411b0ae43be691205eb01ab0a4e7674d54`. The test exercises the same pair controller with a small managed transform stand-in, spherical joint interpolation and the exported rest, pose and sole data. It omits expression playback and rendering. Each 40-second sequence covers starts, stops, several speeds, reversals, both curb directions, one switch and a reset. The test also recomputes contact on the level first twenty seconds using an independent fixed floor height.

The solver measures all 54 tread vertices per shoe after the two-bone solve and toe skinning. A point within 0.52 mm of the sampled surface is compared with its **first** position in that continuous contact. The maximum three-dimensional displacement includes adjacent heel and toe frames even outside the planned stance phase. Earlier tests counted stance alone, which missed motion on toe release. The correction keeps the same material point fixed during roll and preserves the heading through heel strike.

These tests check geometry at sampled poses. They cannot establish visual quality, knee smoothness, contacts between samples, cloth clearance, true player timing or a human playtest. Tight pivots while straddling the curb may still show deep squats. The review path approximates the lawn and curb as separate heights and does not model the edge under each individual tread vertex.

The passing check replays the together clip's lead changes and reversals at 30, 60 and 120 Hz on a straight walk and repeats the curb sequence at 30 and 60 Hz. It checks knee bend direction, measures the closest approach to a straight knee and reports how far a knee travels from the midpoint of its two neighboring poses. Compare these departures at the same sample rate. They flag moments to inspect. They are not a measure of shoe slide. It measures root separation in three windows. Input direction lets the companion begin moving to the clear side before the leader completes the turn. The 0.50 m minimum in this test is a regression threshold for these particular motions, not a guarantee against clipping during free play. Player traces include world-space separation for comparison.
