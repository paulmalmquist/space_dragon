using SpaceDragon.Family;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>The five of them. Generic stand-ins, never anyone's likeness.</summary>
    internal sealed class StoryCast
    {
        public readonly StoryRig paul, maria, luke, luna, lyla;
        public readonly StoryRig[] all;
        public readonly StoryMotion motion;

        public StoryCast(Transform parent, StoryPaint paint)
        {
            motion = new StoryMotion();
            StoryRig Actor(FamilyMember member) => new StoryRig(member, motion, parent, paint);
            paul = Actor(FamilyMember.Paul);
            maria = Actor(FamilyMember.Maria);
            luke = Actor(FamilyMember.Luke);
            luna = Actor(FamilyMember.Luna);
            lyla = Actor(FamilyMember.Lyla);
            all = new[] { paul, maria, luke, luna, lyla };
            foreach (var one in all)
            {
                var member = one.member;
                one.Gaits(member.Idle, member.Stroll, member.Walk, member.Run);
                one.Stand(0);
            }
        }

        public void Tick(float seconds) { foreach (var one in all) if (one.root.gameObject.activeSelf) one.Tick(seconds); }
    }
}
