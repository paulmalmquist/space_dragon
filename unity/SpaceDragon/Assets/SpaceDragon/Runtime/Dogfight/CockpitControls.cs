using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    /// <summary>Camera-local pilot controls. Both gloves move with their grips.
    /// The two instances share one solid mesh and one palette material.</summary>
    internal sealed class CockpitControls : System.IDisposable
    {
        const float Unit = .5f / 900;
        static readonly Vector3 Pivot = Project(104, 933, 0);
        readonly Transform left, right;
        readonly Mesh mesh;
        readonly Texture2D paint, lights;
        readonly Material alloy;

        // Outside the brow, the view is centred at 800,450 in a 1600x900 frame.
        // Work in that frame with positive relief measured back toward the eye.
        static Vector3 Project(float x, float y, float relief)
        {
            float z = .5f - relief * Unit;
            return new Vector3((x - 800) * z / 900, (450 - y) * z / 900, z);
        }

        public CockpitControls(Transform parent)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new System.InvalidOperationException("Pilot controls require the retained URP Lit shader.");
            try
            {
                var body = new Builder();
                body.Stick();
                body.Glove();
                mesh = body.Finish();
                paint = Palette(false);
                lights = Palette(true);
                alloy = new Material(shader) { name = "Pilot / basalt and titanium" };
                alloy.SetTexture("_BaseMap", paint);
                alloy.SetTexture("_EmissionMap", lights);
                alloy.SetColor("_EmissionColor", Color.white);
                alloy.EnableKeyword("_EMISSION");
                alloy.SetFloat("_Metallic", .38f);
                alloy.SetFloat("_Smoothness", .41f);
                left = Part(parent, "Port flight stick");
                right = Part(parent, "Starboard flight stick");
                right.localScale = new Vector3(-1, 1, 1);
                Pose(0, 0, 0);
            }
            catch { Dispose(); throw; }
        }

        Transform Part(Transform parent, string name)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var surface = part.AddComponent<MeshRenderer>();
            surface.sharedMaterial = alloy;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            surface.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return part.transform;
        }

        public void Pose(float steerX, float steerY, float throttle)
        {
            float roll = Mathf.Clamp(steerX, -1, 1);
            float pitch = Mathf.Clamp(steerY, -1, 1);
            float power = Mathf.Clamp01(throttle);
            // Rotate about the gimbals under the sill. The port lever advances
            // slightly with throttle. Never move the camera or the aiming ray.
            left.localPosition = Pivot + Vector3.up * ((4 * power - 5 * pitch) * Unit);
            right.localPosition = new Vector3(-Pivot.x, Pivot.y - 6 * pitch * Unit, Pivot.z);
            left.localRotation = Quaternion.Euler(1.1f * pitch + .8f * power, 0, -2.2f * roll);
            right.localRotation = Quaternion.Euler(1.6f * pitch, 0, -3.2f * roll);
        }

        public void Dispose()
        {
            if (left != null) Release(left.gameObject);
            if (right != null) Release(right.gameObject);
            Release(mesh); Release(alloy); Release(paint); Release(lights);
        }

        static void Release(Object asset)
        {
            if (asset == null) return;
            if (Application.isPlaying) Object.Destroy(asset);
            else Object.DestroyImmediate(asset);
        }

        const int Gap = 0, Rubber = 1, Leather = 2, Graphite = 3, Blue = 4, Edge = 5,
            Nickel = 6, Copper = 7, Amber = 8, Lamp = 9, Ice = 10;
        static readonly Color[] Trim = {
            new Color(.006f,.008f,.013f), new Color(.016f,.019f,.024f), new Color(.038f,.046f,.058f),
            new Color(.063f,.079f,.102f), new Color(.105f,.15f,.204f), new Color(.20f,.265f,.33f),
            new Color(.39f,.47f,.51f), new Color(.39f,.15f,.046f), new Color(.84f,.33f,.055f),
            new Color(1,.51f,.067f), new Color(.24f,.70f,.96f)
        };

        static Texture2D Palette(bool emission)
        {
            var atlas = new Texture2D(Trim.Length, 1, TextureFormat.RGBA32, false, true)
            {
                name = emission ? "Pilot / inset lamps" : "Pilot / armour palette",
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point
            };
            for (int i = 0; i < Trim.Length; i++)
            {
                Color c = Trim[i];
                if (emission && i < Lamp) c *= .18f;
                c.a = 1;
                atlas.SetPixel(i, 0, c);
            }
            atlas.Apply(false, true);
            return atlas;
        }

        // The left stick is built once. Each section is a closed ring whose
        // winding follows its axis. Chamfers have their own normals and paint.
        sealed class Builder
        {
            readonly List<Vector3> points = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> indices = new List<int>();

            void Vertex(Vector3 p, int colour)
            {
                points.Add(Project(p.x, p.y, p.z) - Pivot);
                uv.Add(new Vector2((colour + .5f) / Trim.Length, .5f));
            }

            void Face(Vector3[] ring, int colour, bool reverse = false)
            {
                int start = points.Count;
                foreach (var v in ring) Vertex(v, colour);
                for (int i = 2; i < ring.Length; i++)
                {
                    indices.Add(start);
                    indices.Add(start + (reverse ? i : i - 1));
                    indices.Add(start + (reverse ? i - 1 : i));
                }
            }

            void Band(Vector3[] from, Vector3[] to, int colour)
            {
                for (int i = 0; i < from.Length; i++)
                {
                    int j = (i + 1) % from.Length, k = points.Count;
                    Vertex(from[i], colour); Vertex(from[j], colour);
                    Vertex(to[j], colour); Vertex(to[i], colour);
                    indices.Add(k); indices.Add(k+1); indices.Add(k+2);
                    indices.Add(k); indices.Add(k+2); indices.Add(k+3);
                }
            }

            static Vector3[] Ring(Vector3 centre, Vector3 u, Vector3 v, bool round = false)
            {
                if (!round) return new[] {
                    centre - u * .68f - v, centre + u * .68f - v, centre + u - v * .61f, centre + u + v * .61f,
                    centre + u * .68f + v, centre - u * .68f + v, centre - u + v * .61f, centre - u - v * .61f
                };
                var circle = new Vector3[12];
                for (int i = 0; i < circle.Length; i++)
                {
                    float a = i * Mathf.PI / 6;
                    circle[i] = centre + u * Mathf.Cos(a) + v * Mathf.Sin(a);
                }
                return circle;
            }

            // Cross sections from top to bottom. Palm, cuff and grip each
            // taper independently, so their silhouettes interlock in profile.
            void Shell(params (float x, float y, float z, float rx, float rz, int finish)[] sections)
            {
                Vector3[] previous = null;
                foreach (var s in sections)
                {
                    var loop = Ring(new Vector3(s.x, s.y, s.z), Vector3.right * s.rx, Vector3.back * s.rz);
                    if (previous == null) Face(loop, s.finish, true);
                    else Band(previous, loop, s.finish);
                    previous = loop;
                }
                Face(previous, sections[sections.Length - 1].finish);
            }

            // Extruded panel, key or knob, including a recessed side and a milled edge.
            void Plate(float x, float y, float z, float rx, float ry, float angle,
                int surface, int rim, bool round = false)
            {
                Vector3 c = new Vector3(x, y, z);
                float a = angle * Mathf.Deg2Rad;
                Vector3 u = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * rx;
                Vector3 v = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0) * ry;
                float bevel = Mathf.Min(4, Mathf.Min(rx, ry) * .32f);
                var bottom = Ring(c - Vector3.forward * (bevel + 6), u, v, round);
                var waist = Ring(c - Vector3.forward * bevel, u, v, round);
                var top = Ring(c, u * (1 - bevel / rx), v * (1 - bevel / ry), round);
                Band(bottom, waist, Gap);
                Band(waist, top, rim);
                Face(top, surface);
            }

            void Joint(Vector3 a, Vector3 b, float r, int colour)
            {
                Vector3 axis = (b - a).normalized;
                Vector3 u = Vector3.Cross(axis, Vector3.forward).normalized * r;
                Vector3 v = Vector3.Cross(axis, u);
                var root = Ring(a - axis * (.6f * r), u * .65f, v * .65f, true);
                var start = Ring(a, u, v, true);
                var end = Ring(b, u, v, true);
                var tip = Ring(b + axis * (.6f * r), u * .65f, v * .65f, true);
                Face(root, Rubber, true);
                Band(root, start, Rubber);
                Band(start, end, colour);
                Band(end, tip, Leather);
                Face(tip, Rubber);
            }

            void Bolt(float x, float y, float z)
            {
                Plate(x,y,z,4,4,0,Edge,Gap,true);
                Plate(x,y,z+1,1.8f,1.8f,0,Gap,Graphite);
            }

            public void Stick()
            {
                // A forward-raked shaft widens into a machined switch housing.
                Shell((157,726,-8,33,23,Graphite), (156,731,-7,44,32,Edge),
                      (155,738,-6,50,38,Blue), (153,743,-6,51,39,Graphite),
                      (149,766,-4,51,39,Graphite), (146,775,-3,47,35,Blue),
                      (144,783,-3,37,30,Edge), (143,787,-2,33,29,Gap),
                      (137,819,0,31,29,Rubber), (128,873,0,32,30,Rubber),
                      (128,878,0,40,36,Blue), (126,883,0,42,38,Graphite),
                      (126,887,0,42,38,Copper), (124,893,0,39,34,Gap),
                      (118,936,0,35,31,Graphite));
                for (int i = 0; i < 4; i++)
                    Plate(120-i, 894+i*7, 39, 43+i*2, 3, 0, Rubber, Graphite);
                Plate(151,754,38,44,21,5,Gap,Blue);
                Plate(151,754,40,40,18,5,Graphite,Rubber);
                // Hat switch, four recessed indicators and the thumb key.
                Plate(130,753,46,15,15,0,Gap,Edge,true);
                Plate(130,753,50,12,12,0,Graphite,Blue,true);
                Plate(130,753,52,8,3,5,Gap,Leather);
                Plate(130,753,52,3,8,5,Gap,Leather);
                Plate(130,753,54,3,3,0,Nickel,Edge,true);
                Plate(166,746,43,17,5,5,Gap,Rubber);
                for (int i = 0; i < 4; i++)
                    Plate(155+i*7,745+i*.65f,45,2.4f,2.2f,5,i < 3 ? Ice : Blue,Graphite);
                Plate(168,767,47,17,13,7,Rubber,Gap);
                Plate(168,765,52,13,10,7,Copper,Amber);
                Plate(168,762,54,9,2.2f,7,Lamp,Amber);
                Bolt(113,769,36);
                Bolt(195,749,31);
                // A guard above the index finger and a knurled inboard rocker.
                Plate(103,772,19,10,17,-17,Graphite,Edge);
                Plate(103,771,21,5,10,-17,Copper,Amber);
                Plate(190,776,22,8,12,12,Gap,Blue);
                for (int i = 0; i < 3; i++)
                    Plate(191-i,770+i*5,24,5,1.6f,12,Edge,Graphite);
            }

            public void Glove()
            {
                // Four fingers round the far side of the handle. The distal
                // segments return on the inside, below the thumb ledge.
                for (int i = 0; i < 4; i++)
                {
                    float y = 797 + 21*i;
                    float x = 87 - 4*i + (i == 3 ? 4 : 0);
                    float end = 179 - 3*i - (i == 3 ? 4 : 0);
                    float r = 11.5f - i * .58f;
                    var knuckle = new Vector3(x+8, y+6, 65);
                    var outside = new Vector3(x-6, y-3, 15);
                    var fold = new Vector3(x+24, y-4, -35);
                    var reach = new Vector3(end-9, y, -29);
                    var tip = new Vector3(end, y+2, 12);
                    Joint(knuckle, outside, r+1, Leather);
                    Joint(outside, fold, r, Rubber);
                    Joint(fold, reach, r, Leather);
                    Joint(reach, tip, r, Graphite);
                    Plate(end, y+1, 21, r*.81f, r*.73f, 14, Leather, Graphite);
                    Plate(x, y, 70, 16-i, 11, 17, Graphite, Rubber);
                    Plate(x-2, y-1, 73, 11-i, 7, 17, Blue, Edge);
                }
                // Back of the hand and the scalloped wrist seal.
                Shell((112,788,58,13,13,Leather), (109,797,61,25,21,Graphite),
                      (103,823,69,34,26,Leather), (95,852,79,46,27,Leather),
                      (87,876,89,42,29,Rubber), (82,888,97,41,28,Graphite),
                      (75,901,102,47,30,Rubber), (68,935,114,45,28,Leather));
                Plate(99,841,110,33,38,20,Rubber,Leather);
                Plate(100,838,115,29,35,20,Graphite,Edge);
                Plate(103,830,117,22,23,20,Blue,Graphite);
                Plate(105,826,120,15,5,20,Gap,Rubber);
                Plate(105,826,121,10,2,20,Lamp,Copper);
                for (int i = 0; i < 3; i++)
                    Plate(96-2*i,852+i*5,117,14-i*2,1.6f,20,Gap,Blue);
                Bolt(81,843,116);
                // Opposed thumb sweeps across the inside of the stick face.
                Joint(new Vector3(114,851,88),new Vector3(142,827,85),18,Leather);
                Joint(new Vector3(141,827,85),new Vector3(155,805,79),16,Graphite);
                Joint(new Vector3(155,805,79),new Vector3(164,782,69),14,Leather);
                Plate(138,826,102,15,20,37,Blue,Graphite);
                Plate(138,826,105,9,13,37,Graphite,Edge);
                Plate(161,790,91,13,17,22,Graphite,Rubber);
                Plate(162,787,94,10,12,22,Blue,Edge);
                // Wrist lock ring runs off the bottom of the frame.
                Plate(82,889,138,53,17,18,Graphite,Gap);
                Plate(83,885,141,50,8,18,Blue,Edge);
                Plate(90,888,144,21,8,18,Rubber,Graphite);
                for (int i = 0; i < 3; i++)
                    Plate(78+11*i,884+3.5f*i,146,3.6f,4,36,i==0 ? Lamp : Copper,Amber);
            }

            public Mesh Finish()
            {
                var result = new Mesh { name = "Pilot / gauntlet and control" };
                result.SetVertices(points);
                result.SetUVs(0, uv);
                result.SetTriangles(indices, 0);
                result.RecalculateNormals();
                result.UploadMeshData(true);
                return result;
            }
        }
    }
}
