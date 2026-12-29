using System.Collections.Generic;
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
            Material[] Skin(string body, string head) => new[]
            {
                paint.Textured(body + "_body.jpg", body + "_body_n.jpg", body + "_body_m.png", .9f),
                paint.Textured(head + "_head.jpg", head + "_head_n.jpg", head + "_head_m.png", .92f, .8f)
            };
            StoryRig Actor(string name, string original, string head, int seed)
            {
                var id = name.ToLowerInvariant();
                string home = "tripo_" + id + ".home";
                if (StoryFiles.Has(home))
                    return new StoryRig(name, null, motion, parent, null, seed, home, paint);
                // Old chapter players predate fitted actors and have only SDM3.
                return new StoryRig(name, original + ".sdm", motion, parent, Skin(id, head), seed);
            }
            paul = Actor("Paul", "paul", "paul", 11);
            maria = Actor("Maria", "maria", "maria", 23);
            luke = Actor("Luke", "luke", "luke", 37);
            luna = Actor("Luna", "luna", "girl", 41);
            lyla = Actor("Lyla", "luna", "girl", 59);
            all = new[] { paul, maria, luke, luna, lyla };
            paul.Gaits("m.idle", "m.stroll", "m.walk", "m.jog");
            luke.Gaits("m.idle2", "m.stroll", "m.walk", "m.run");
            maria.Gaits("f.idle", "f.stroll", "f.walk", "f.run");
            luna.Gaits("f.idle2", "f.funnywalk", "f.funnywalk", "f.funnyrun");
            lyla.Gaits("f.idle", "f.stroll", "f.funnywalk", "f.funnyrun");
            foreach (var one in all)
            {
                if (one.figure == null) paint.Keep(one.skin.sharedMesh);
                one.Stand(0);
            }
        }

        public void Tick(float seconds) { foreach (var one in all) if (one.root.gameObject.activeSelf) one.Tick(seconds); }
    }
}
