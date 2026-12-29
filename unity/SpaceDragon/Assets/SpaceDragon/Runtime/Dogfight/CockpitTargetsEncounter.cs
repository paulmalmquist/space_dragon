using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    public sealed partial class DogfightEncounter
    {
        readonly CockpitTargeting cockpitTargets = new CockpitTargeting();
        readonly List<int> cockpitLive = new List<int>();
        readonly List<EnemyView> cockpitTagged = new List<EnemyView>(CockpitTargeting.Capacity);

        EnemyView CockpitContact(int id)
        {
            if (id >= 0)
                foreach (var enemy in enemies)
                    if (enemy.CombatId == id && !enemy.Dead) return enemy;
            return null;
        }

        public EnemyView CockpitPick => cockpitTargets.Active ? CockpitContact(cockpitTargets.Pick) : null;
        public string CockpitPickId => CockpitPick?.Id ?? "";
        public int CockpitRippleRemaining => cockpitTargets.Remaining;
        public int CockpitTagCount => CockpitTags.Count;
        public IReadOnlyList<EnemyView> CockpitTags
        {
            get
            {
                // A hit can kill a contact between reading input and drawing the HUD.
                int count = 0;
                if (cockpitTargets.Active)
                    for (int i = 0; i < cockpitTargets.Tags.Count; i++)
                    {
                        var enemy = CockpitContact(cockpitTargets.Tags[i]);
                        if (enemy == null) continue;
                        if (count == cockpitTagged.Count) cockpitTagged.Add(enemy);
                        else if (cockpitTagged[count] != enemy) cockpitTagged[count] = enemy;
                        count++;
                    }
                if (count < cockpitTagged.Count) cockpitTagged.RemoveRange(count, cockpitTagged.Count - count);
                return cockpitTagged;
            }
        }

        public int CockpitTagNumber(EnemyView enemy)
        {
            if (enemy == null || enemy.Dead || !cockpitTargets.Active) return 0;
            var tags = CockpitTags;
            for (int i = 0; i < tags.Count; i++) if (tags[i] == enemy) return i + 1;
            return 0;
        }

        public EnemyView CockpitThreat
        {
            get
            {
                EnemyView threat = null;
                if (cockpitTargets.Active)
                    foreach (var enemy in enemies)
                    {
                        if (enemy.Dead || !enemy.Locked && enemy.TargetProgress <= 0) continue;
                        if (threat == null || enemy.Locked && !threat.Locked ||
                            enemy.Locked == threat.Locked && enemy.TargetProgress > threat.TargetProgress)
                            threat = enemy;
                    }
                return threat;
            }
        }

        public Vector3? CockpitLead
        {
            get
            {
                var enemy = CockpitPick;
                if (enemy == null || Blocked(Muzzle, enemy.Position)) return null;
                return CockpitTargeting.Lead(Muzzle, enemy.Position, enemy.RolePilot.Velocity);
            }
        }

        void SwitchCockpitTargets(bool active) => cockpitTargets.Switch(active);
        void CancelCockpitRipple() => cockpitTargets.Cancel();
        void ResetCockpitTargets()
        {
            cockpitTargets.Switch(false);
            cockpitTargets.ClearWave();
            cockpitTagged.Clear();
        }

        void StepCockpitTargets(int cycle, bool tag, float dt)
        {
            if (!cockpitTargets.Active) return;
            if (Dead || comeback.Active) { ResetCockpitTargets(); return; }
            cockpitLive.Clear();
            int preferred = -1;
            float best = float.PositiveInfinity;
            var origin = Muzzle;
            var direction = AimWorld == Vector3.zero ? Flight.Forward : (AimWorld - origin).normalized;
            foreach (var enemy in enemies)
            {
                if (enemy.Dead) continue;
                cockpitLive.Add(enemy.CombatId);
                float distance = (enemy.Position - origin).sqrMagnitude;
                if (enemy.Id == Tactics.LockedTargetId) distance = -1;
                if (distance < best) { best = distance; preferred = enemy.CombatId; }
            }
            cockpitTargets.Step(cockpitLive, preferred, cycle, tag, dt);
            if (cockpitTargets.Remaining == 0) return;
            if (Paused || FollowingMember || !Tactics.CanFireMissiles || missiles.Count >= 12)
            {
                CancelCockpitRipple();
                return;
            }
            // Recheck geometry even during lock grace. A miss does not hold a
            // future shot in reserve for a target that returns minutes later.
            while (cockpitTargets.Remaining > 0)
            {
                var next = CockpitContact(cockpitTargets.Next);
                if (!CockpitInCone(next, direction)) { cockpitTargets.Skip(); continue; }
                if (!pendingMissile && dt > 0 && cockpitTargets.CanFollowUp(Tactics, next.Id))
                    LaunchMissile();
                break;
            }
        }

        bool CockpitInCone(EnemyView enemy, Vector3 direction)
        {
            if (enemy == null) return false;
            Vector3 offset = enemy.Position - Muzzle;
            return offset.magnitude <= tuning.LockRange && Vector3.Angle(direction, offset) <= tuning.LockConeDegrees
                && !Blocked(Muzzle, enemy.Position);
        }

        bool TryCockpitLock(Vector3 direction, out LockCandidate priority)
        {
            priority = default;
            if (!cockpitTargets.Active) return false;
            var contact = CockpitContact(cockpitTargets.Next);
            if (!CockpitInCone(contact, direction)) contact = CockpitPick;
            if (!CockpitInCone(contact, direction))
            {
                contact = null;
                for (int i = 0; i < cockpitTargets.Tags.Count; ++i)
                {
                    var tagged = CockpitContact(cockpitTargets.Tags[i]);
                    if (CockpitInCone(tagged, direction)) { contact = tagged; break; }
                }
            }
            if (contact == null) return false;
            if (Tactics.TrackingTargetId != contact.Id) sound.PlayLockStart();
            priority = new LockCandidate(contact.Id);
            return true;
        }

        void StartCockpitRipple(EnemyView enemy) => cockpitTargets.Launched(enemy.CombatId, Tactics);
        void PrioritizeCockpitBreath() => cockpitTargets.PrioritizeBreath(breathCandidates, Breath);
    }
}
