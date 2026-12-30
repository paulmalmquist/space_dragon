using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace SpaceDragon.Family
{
    // Scene order, a chair number and a rig shared by two people are never
    // identities. This small record also works for helmet-only views without
    // loading a face, textures, animations or a second copy of the character.
    public sealed class FamilyMember
    {
        public readonly string Id, Name, Body, Suit, LegacyHead;
        public readonly Color Plate, Light, Cloth;
        public readonly int Portrait, Seed;
        public readonly float FaceScale, Collar;
        // Ratio to this actor's original bind rig. Used by the figure, clothes
        // and contact points, leaving scene transforms free for placement.
        public float BodyScale => this == Luke ? .914f : 1f;
        public readonly string Idle, Stroll, Walk, Run;
        public readonly FamilyMotion Motion;
        public string Wardrobe => Id + ".home";

        FamilyMember(string name, int portrait, int seed, float scale, float collar, string body, string head,
            Color plate, Color light, Color cloth, string idle, string stroll, string walk, string run,
            float breathRate, float blinkInterval)
        {
            Name = name;
            Id = name.ToLowerInvariant();
            Body = body + ".sdm";
            Suit = Id + ".suit";
            LegacyHead = head;
            Portrait = portrait;
            Seed = seed;
            FaceScale = scale;
            Collar = collar;
            Plate = plate; Light = light; Cloth = cloth;
            Idle = idle; Stroll = stroll; Walk = walk; Run = run;
            Motion = new FamilyMotion(seed, breathRate, blinkInterval);
        }

        public static readonly FamilyMember Paul = new FamilyMember("Paul", 1, 11, 1, .405f, "paul", "paul",
            new Color(.030f, .031f, .036f), new Color(1, .045f, .03f), new Color(.045f, .045f, .052f),
            "m.idle", "m.stroll", "m.walk", "m.jog", 1.62f, 3.12f);
        public static readonly FamilyMember Maria = new FamilyMember("Maria", 2, 23, 1, .143f, "maria", "maria",
            new Color(.52f, .13f, .66f), new Color(.80f, .45f, 1), new Color(.20f, .07f, .27f),
            "f.idle", "f.stroll", "f.walk", "f.run", 1.44f, 3.49f);
        public static readonly FamilyMember Luke = new FamilyMember("Luke", 3, 37, .78f, .166f, "luke", "luke",
            new Color(.045f, .25f, .74f), new Color(1, .55f, .10f), new Color(.075f, .11f, .19f),
            "m.idle2", "m.stroll", "m.walk", "m.run", 1.44f, 4.60f);
        public static readonly FamilyMember Luna = new FamilyMember("Luna", 4, 41, .67f, .682f, "luna", "girl",
            new Color(1, .33f, .58f), new Color(1, .55f, .78f), new Color(.46f, .12f, .26f),
            "f.idle2", "f.funnywalk", "f.funnywalk", "f.funnyrun", 1.8f, 4.23f);
        // Lyla's palette remains provisional. Her legacy skeleton shares a file
        // with Luna, but her figure, atlas, wardrobe and motion are her own.
        public static readonly FamilyMember Lyla = new FamilyMember("Lyla", 5, 59, .67f, .388f, "luna", "girl",
            new Color(.72f, .75f, .80f), new Color(.55f, .85f, 1), new Color(.19f, .21f, .25f),
            "f.idle", "f.stroll", "f.funnywalk", "f.funnyrun", 1.53f, 3.86f);

        public static readonly IReadOnlyDictionary<string, FamilyMember> ById = Index();
        static IReadOnlyDictionary<string, FamilyMember> Index()
        {
            var members = new Dictionary<string, FamilyMember>(StringComparer.OrdinalIgnoreCase);
            foreach (var member in new[] { Paul, Maria, Luke, Luna, Lyla }) members.Add(member.Id, member);
            return new ReadOnlyDictionary<string, FamilyMember>(members);
        }

        public static float SeamPulse(float seconds, bool reduced) =>
            reduced ? 1 : 1 + .16f * Mathf.Sin(seconds * 1.9f);
    }
}
