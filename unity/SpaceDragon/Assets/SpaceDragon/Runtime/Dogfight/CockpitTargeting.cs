using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    // Tags express a preference. Only TacticalState and BreathState can grant
    // a lock, spend a missile charge, or consume a completed word.
    internal sealed class CockpitTargeting
    {
        public const int Capacity = 3;
        readonly List<int> tags = new List<int>(Capacity);
        readonly List<int> pending = new List<int>(Capacity - 1);
        int budget;
        float remainingTime;
        public bool Active { get; private set; }
        public int Pick { get; private set; } = -1;
        public IReadOnlyList<int> Tags => tags;
        public int TagNumber(int id) => tags.IndexOf(id) + 1;
        public int Remaining => Math.Min(budget, pending.Count);
        public int Next => Remaining == 0 ? -1 : pending[0];

        public void Switch(bool active)
        {
            Active = active;
            if (!active) Cancel();
        }

        public void ClearWave()
        {
            Cancel();
            tags.Clear();
            Pick = -1;
        }

        public void Cancel()
        {
            pending.Clear();
            budget = 0;
            remainingTime = 0;
        }

        static int Index(IReadOnlyList<int> ids, int id)
        {
            for (int i = 0; i < ids.Count; i++) if (ids[i] == id) return i;
            return -1;
        }

        // Preserve the current pick across changes of range and heading.
        // The adapter only passes live contacts, in stable encounter order.
        public void Step(IReadOnlyList<int> live, int preferred, int cycle, bool tag, float dt)
        {
            if (!Active) return;
            if (live.Count == 0) { ClearWave(); return; }
            for (int i = tags.Count-1; i >= 0; --i)
                if (Index(live, tags[i]) < 0) tags.RemoveAt(i);
            for (int i = pending.Count-1; i >= 0; --i)
                if (!tags.Contains(pending[i])) pending.RemoveAt(i);
            if (Remaining > 0)
            {
                if (dt > 0) remainingTime -= dt;
                if (cycle != 0 || tag || remainingTime <= 0) Cancel();
            }
            int at = Index(live, Pick);
            if (at < 0) at = Math.Max(0, Index(live, preferred));
            Pick = live[(at + Math.Sign(cycle) + live.Count) % live.Count];
            if (tag && !tags.Remove(Pick) && tags.Count < Capacity) tags.Add(Pick);
        }

        // Called only after the normal launcher has accepted and spent a shot.
        // Snapshot the remaining charges. Never wait for a future recharge.
        public void Launched(int id, TacticalState weapons)
        {
            if (!Active || !weapons.CanFireMissiles || !tags.Contains(id)) { Cancel(); return; }
            if (Remaining > 0)
            {
                if (id != Next) { Cancel(); return; }
                pending.RemoveAt(0);
                budget--;
            }
            else
            {
                foreach (int target in tags) if (target != id) pending.Add(target);
                budget = weapons.MissileCharges;
            }
            // A disrupted pass times out instead of firing long after the trigger.
            if (Remaining == 0) Cancel();
            else remainingTime = 2 * weapons.AcquireSeconds;
        }

        public void Skip() { if (Remaining > 0) pending.RemoveAt(0); }

        public bool CanFollowUp(TacticalState weapons, int contact, LockCandidate current) =>
            Remaining > 0 && contact == Next && weapons.CanFireMissiles && weapons.HasConfirmedLock &&
            current.IsValid && current.Id == weapons.LockedTargetId;

        // Prefer one unacquired tag inside the ordinary dwell circle. Never
        // relax its error, visibility or range. Retain the other observations
        // so BreathState can still expire a dead or occluded lock normally.
        public void PrioritizeBreath(List<BreathCandidate> frame, BreathState breath)
        {
            if (!Active || tags.Count == 0 || breath.Phase != BreathPhase.Ready) return;
            int chosen = PreferredBreath(frame, breath);
            if (chosen < 0) return;
            for (int i = 0; i < frame.Count; i++)
            {
                var other = frame[i];
                if (other.Id == chosen) continue;
                other.Error = float.PositiveInfinity;
                frame[i] = other;
            }
        }

        int PreferredBreath(List<BreathCandidate> frame, BreathState breath)
        {
            int[] locked = breath.LockedIds;
            int occupied = 0;
            foreach (int id in tags)
            {
                for (int i = 0; i < frame.Count; ++i)
                {
                    var ship = frame[i];
                    if (ship.Id != id || ship.Dead || !ship.Eligible ||
                        !(ship.Distance > 0 && ship.Distance <= BreathState.Range) ||
                        !(ship.Error >= 0 && ship.Error <= BreathState.LockRadius)) continue;
                    if (Array.IndexOf(locked, id) < 0 || ++occupied >= breath.Capacity) return id;
                    break;
                }
            }
            return -1;
        }

        // Both wing ray tests are instantaneous. Their visual endpoints follow
        // the moving hull for the time the actual bolt takes to land.
        public static Vector3? Lead(Vector3 origin, Vector3 position, Vector3 velocity)
        {
            float distance = Vector3.Distance(origin, position);
            if (!(distance > 0 && distance <= WingLaserQuery.Range) || !TacticalState.Finite(velocity)) return null;
            return position + velocity * LaserBolt.TravelSeconds(origin, position);
        }
    }
}
