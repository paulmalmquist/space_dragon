using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>The lake and canals, and picking the night up again partway through.</summary>
    internal sealed partial class StoryNight
    {
        private Material waterPaint;
        private void BuildTown()
        {
            var file = new StoryFiles.Reader(StoryFiles.Bytes("town_water.sds"), "SDT1");
            file.One<int>(); file.Text(); int verts = file.One<int>(); file.One<int>();
            var v = file.Many<Vector3>(verts); file.Many<Small4>(verts); file.Many<ushort>(verts * 2);
            var f = new List<int>(); for (int s = 0; s < 3 && !file.Done; s++) f.AddRange(file.Many<int>(file.One<int>()));
            var uv = new Vector2[verts]; for (int i = 0; i < verts; i++) uv[i] = new Vector2(v[i].x, v[i].z) / 9f;
            waterPaint = paint.Textured("water_c.jpg", "water_n.jpg", "water_m.png", .94f, .45f); waterPaint.SetColor("_BaseColor", new Color(.006f, .012f, .020f));
            var mesh = paint.Keep(new Mesh { name = "Story.water", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }); mesh.vertices = v; mesh.uv = uv; mesh.SetTriangles(f, 0);
            var up = new Vector3[verts]; var along = new Vector4[verts]; for (int i = 0; i < verts; i++) { up[i] = Vector3.up; along[i] = new Vector4(1, 0, 0, -1); } mesh.normals = up; mesh.tangents = along; mesh.RecalculateBounds();
            water = Thing("Story.water", mesh, waterPaint).GetComponent<MeshRenderer>(); water.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        private void Water()
        {
            float t = (float)clock; var by = new Vector2(t * .021f, t * .013f);
            waterPaint.SetTextureOffset("_BaseMap", by); waterPaint.SetTextureOffset("_BumpMap", by);
        }
        protected override void Arrange(int from)
        {
            SetRoom(); Outside(from > 1); cover = 0; coverGoal = 0;
            if (from < 3) return;
            foreach (var c in cubes) c.gameObject.SetActive(false);
            GoOutside();
            Stand(luna, LunaSpot, Landing); Stand(maria, MariaSpot, Landing); Stand(lyla, LylaSpot, Landing); Stand(paul, PaulSpot, Landing); Stand(luke, LukeSpot, Landing);
            AllWatch(() => PodHeart);
            voice.Hold("m_yard", .45f, 1);
            if (from > 3) { SetFence(87); podGlow = .8f; suits[paul].Show(suits[paul].reach); Stand(paul, new Vector3(4.52f, 0, 4.38f), MariaSpot); }
            if (from > 4) suits[maria].Show(suits[maria].reach);
            if (from > 5) suits[luke].Show(suits[luke].reach);
            if (from > 6) { suits[luna].Show(suits[luna].reach); puddle.enabled = true; pink = 1; PuddleLook(); Slick(1); Stand(luna, new Vector3(4.86f, 0, 2.86f), Landing); Put(paul, 3.80f, 3.45f, 90); Put(maria, 3.12f, 2.92f, 90); Put(lyla, 3.22f, 2.22f, 80); Put(luke, 2.72f, 1.78f, 70); }
            if (from > 7)
            {
                suits[lyla].Show(suits[lyla].reach); SetPod(1); podGlow = 1.2f; if (!light.Contains(Hologram)) light.Add(Hologram); mapShow = 1; marked = 7;
                ghostTurn = 58; Stand(paul, PaulSee, Landing); Stand(maria, MariaSee, Landing); Stand(luna, LunaSee, Landing); Stand(lyla, LylaSee, Landing); Stand(luke, LukeSee, Landing);
            }
        }
    }
}
