using System;
using System.Collections.Generic;

namespace SpaceDragon.Traversal
{
    /// <summary>Pass through each signal's column, then stand on the receiver roof to transmit the SOS.</summary>
    public static class RelayRunProgress
    {
        public static void Guide(PlaygroundSession session, double forward, double right, ref double moveX, ref double moveZ)
        {
            if (forward < 0.2 || Math.Abs(right) > 0.12 || session.Hero.mode == HeroMode.Climb) return;
            foreach (var signal in session.World.sparks)
            {
                if (session.IsCollected(signal.id)) continue;
                double dx = signal.x - session.Hero.x, dz = signal.z - session.Hero.z;
                double distance = Math.Sqrt(dx * dx + dz * dz);
                if (distance >= 0.01 && dx * moveX + dz * moveZ >= 0.67 * distance * forward)
                {
                    moveX = dx * forward / distance;
                    moveZ = dz * forward / distance;
                }
                break;
            }
        }

        public static bool Collect(TraversalWorld world, HeroState hero, ISet<string> collected)
        {
            bool changed = false;
            foreach (var spot in world.sparks)
            {
                if (collected.Contains(spot.id)) continue;
                double dx = hero.x - spot.x, dz = hero.z - spot.z;
                if (dx * dx + dz * dz > RelayRunData.Reach * RelayRunData.Reach) continue;
                if (spot.id == RelayRunData.Receiver &&
                    (collected.Count != world.sparks.Length - 1 || hero.mode != HeroMode.Ground || hero.groundId != "tower")) continue;
                changed |= collected.Add(spot.id);
            }
            return changed;
        }
    }
}
