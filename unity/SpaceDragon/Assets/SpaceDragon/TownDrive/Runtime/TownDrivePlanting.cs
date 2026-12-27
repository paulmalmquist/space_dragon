using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>Understory for the existing trees and banks. All positions
    /// follow the v001 ground meshes. No colliders, save data or scene RNG.</summary>
    internal sealed partial class TownDrivePlanting : IDisposable
    {
        private readonly List<Bed> beds = new List<Bed>(64);
        private readonly Material leaves;
        private readonly Texture2D atlas;
        private float time;

        // The low planting at each tree stops short of the sidewalk and the
        // parking pads. These are original trunk positions, not new trees.
        private static readonly Vector2[] Trunks =
        {
            new Vector2(2.58f,-31.56f), new Vector2(-34.91f,-18.27f),
            new Vector2(-62.29f,-20.84f), new Vector2(-103.91f,-57.80f),
            new Vector2(-135.80f,-32.87f), new Vector2(-126.78f,-65.12f),
            new Vector2(-124.23f,-87.05f), new Vector2(-120.18f,-161.70f),
            new Vector2(-126.03f,-232.37f), new Vector2(-126.65f,-256.35f),
            new Vector2(-163.42f,-269.33f)
        };

        // Littoral bands at the two west ponds. Gaps preserve long views to
        // the opposite shore. Avoid the path, the ibis pair and the gate.
        private static readonly Vector2[] Shore =
        {
            new Vector2(-165.4f,-70), new Vector2(-167.2f,-84),
            new Vector2(-166.2f,-90), new Vector2(-162.6f,-110),
            new Vector2(-161.8f,-115), new Vector2(-161.1f,-146),
            new Vector2(-161.4f,-151), new Vector2(-163.0f,-165),
            new Vector2(-166.7f,-194), new Vector2(-162.8f,-205),
            new Vector2(-162.7f,-219), new Vector2(-162.7f,-222),
            new Vector2(-163.9f,-238)
        };

        // Measured stations of the palms on the two divided stretches.
        // Deliberately skip the turn pockets and gaps in the raised median.
        private static readonly int[] MedianPalms =
        {
            432,480,528,576,624,672,720,768,816,
            960,984,1008,1032,1056,1152,1176,1200,1224,1248,1272,1296
        };

        private readonly struct Bed
        {
            public readonly GameObject Root;
            public readonly Mesh Mesh;
            public readonly Vector3 Origin;
            public readonly float Gust, Phase;
            public readonly bool AtEntry;
            public Bed(GameObject root, Mesh mesh, Vector3 origin, float gust, bool entry)
            {
                Root = root; Mesh = mesh; Origin = origin; Gust = gust; AtEntry = entry;
                Phase = origin.x * .52f - origin.z * .81f;
            }
        }

        public TownDrivePlanting(Transform host, DriveRoute route)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null || route == null) return;
            atlas = Foliage.MakeAtlas();
            leaves = new Material(shader) { name = "Town Drive · fronds and mulch" };
            leaves.SetTexture("_BaseMap", atlas);
            leaves.SetFloat("_Smoothness", .20f);
            leaves.SetFloat("_Cull", (float)CullMode.Off);
            leaves.doubleSidedGI = true;

            var brush = new Foliage();
            void Place(string name, Vector3 anchor, float gust = 0, bool entry = false)
            {
                var go = new GameObject(name);
                go.SetActive(false);
                go.transform.SetParent(host, false);
                go.transform.position = anchor;
                var mesh = brush.Finish(name);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = leaves;
                renderer.shadowCastingMode = ShadowCastingMode.TwoSided;
                beds.Add(new Bed(go, mesh, anchor, gust, entry));
            }

            // The five timber boxes belong to the open house, which is absent
            // on a quick drive. Leaves are rooted in each box's inset soil.
            for (int i = 0; i < 5; i++)
            {
                brush.WindowBox(i);
                Place("Starpass · crotons and bromeliads", new Vector3(12.14f,.437f,-13.49f-1.38f*i), .72f, true);
            }

            // Beneath the palm in the existing round bed opposite the porch.
            brush.PalmGarden();
            Place("Starpass · silver palmetto", new Vector3(7,-.069f,-14));

            for (int i = 0; i < Trunks.Length; i++)
            {
                Vector2 p = Trunks[i];
                if (!OffRoad(route,p)) continue;
                brush.TreeRing(i);
                Place("Town Drive · mulched tree ring", new Vector3(p.x,-.069f,p.y));
            }
            for (int i = 0; i < Shore.Length; i++)
            {
                Vector2 p = Shore[i];
                if (!OffRoad(route,p)) continue;
                brush.Reeds(i);
                Place("Winston · pickerelweed and rushes", new Vector3(p.x,-.105f,p.y), 1.25f);
            }

            foreach (int station in MedianPalms)
            {
                if (route.Length <= station) break;
                var p = route.PointAtDistance(station);
                var section = route.Data.sections[p.sectionIndex];
                if (section.medianWidth < 5 || section.lanes < 3) continue;
                brush.Island(station, (float)p.yaw);
                Place("Town Drive · median muhly",new Vector3((float)p.x,.115f,(float)p.z));
            }
        }

        private static bool OffRoad(DriveRoute route, Vector2 p)
        {
            var nearest = route.Nearest(p.x,p.y);
            return nearest.distance >= DriveRoute.RoadHalfWidth(route.Data.sections[nearest.sectionIndex]) + 3;
        }

        public void Tick(Vector3 eye, bool homeWalk, float seconds = 0)
        {
            // A small breeze on the soft shore grass and patio plants only.
            // Rotate around each soil pivot, never the surrounding ground or
            // existing trees. Filter by distance before evaluating the gust.
            time += Mathf.Clamp(seconds,0,.1f);
            foreach (var bed in beds)
            {
                float range = bed.Root.activeSelf ? 122 : 110;
                bool active = (!bed.AtEntry || homeWalk) && (eye - bed.Origin).sqrMagnitude < range * range;
                if (active != bed.Root.activeSelf) bed.Root.SetActive(active);
                if (!active || bed.Gust == 0 || seconds <= 0) continue;
                float wind = Mathf.Sin(time * 1.37f + bed.Phase) * .6f +
                             Mathf.Sin(time * 2.27f + bed.Phase * .3f) * .4f;
                bed.Root.transform.localRotation = Quaternion.AngleAxis(
                    wind * bed.Gust, new Vector3(.45f,0,.89f));
            }
        }

        public void Dispose()
        {
            foreach (var bed in beds)
            {
                Release(bed.Root);
                Release(bed.Mesh);
            }
            beds.Clear();
            Release(leaves);
            Release(atlas);
        }

        private static void Release(Object item)
        {
            if (item == null) return;
            if (Application.isPlaying) Object.Destroy(item);
            else Object.DestroyImmediate(item);
        }
    }
}
