using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>Local sources, contact shading and the scoped daylight rig.
    /// Keep the imported sky, exposure and wet finishes intact.</summary>
    internal sealed class TownDriveLightPass : IDisposable
    {
        private readonly Transform van, camera, footprint;
        private readonly Vector3 originalPosition;
        private readonly Quaternion originalRotation, flatRotation;
        private readonly Light courtesy;
        private readonly TownDriveDaylight daylight;
        private float glow;

        private readonly bool mappedRoad;

        public TownDriveLightPass(Transform host, Transform van, Transform camera, bool mappedRoad = false)
        {
            this.mappedRoad = mappedRoad;
            this.van = van;
            this.camera = camera;
            // Keep the imported body + four tyre mask, including its texture,
            // transparency and material. The driveway rises above its usual
            // 35 mm offset and the card mustn't roll with the suspension.
            foreach (var node in van.GetComponentsInChildren<Transform>(true))
            {
                if (node.name != "drive.car.occlusion-footprint") continue;
                footprint = node;
                originalPosition = node.localPosition;
                originalRotation = node.localRotation;
                flatRotation = Quaternion.Inverse(van.rotation) * node.rotation;
                break;
            }

            // Aim down from the driver's existing map-light lens. Only the
            // driver's side of the cabin is in range during boarding or exit.
            courtesy = Spot(host, "Van · map light", new Color(1, .83f, .64f), 1.13f, 102);
            courtesy.enabled = false;
            daylight = new TownDriveDaylight(host.gameObject.scene);
        }

        private static Light Spot(Transform parent, string name, Color color, float range, float angle)
        {
            var lamp = new GameObject(name).AddComponent<Light>();
            lamp.transform.SetParent(parent, false);
            lamp.type = LightType.Spot;
            lamp.color = color;
            lamp.range = range;
            lamp.spotAngle = angle;
            lamp.innerSpotAngle = angle * .5f;
            lamp.shadows = LightShadows.None;
            return lamp;
        }

        // Difference between the street and the skew concrete apron. The
        // axles cross its tapered edge separately, so use their mean height.
        internal static float ApronLift(Vector3 position)
        {
            float x = position.x - (float)DriveDeparture.VanX;
            float z = position.z - (float)DriveDeparture.VanZ;
            if (Mathf.Abs(x) > 18 || Mathf.Abs(z) > 7) return 0;
            float s = Mathf.Sin((float)DriveDeparture.VanYaw);
            float c = Mathf.Cos((float)DriveDeparture.VanYaw);
            float forward = x*s + z*c, side = x*c - z*s;
            float front = Mathf.Clamp01((13.6f - forward) / 1.6f);
            float rear = Mathf.Clamp01((16.6f - forward) / 1.6f);
            return .031f * (front + rear) * Mathf.Clamp01(forward + 7) * Mathf.Clamp01(4.5f - Mathf.Abs(side));
        }

        public void Tick(float dt, bool paused, bool snap, double door = 0, bool inLane = false)
        {
            daylight.Tick(dt, paused);
            var p = van.position;
            if (footprint != null)
            {
                // In the plaza the van is aligned to the ramp, without
                // suspension lean. Use the same plane for its contact card.
                if (inLane)
                    footprint.SetPositionAndRotation(van.TransformPoint(0,.035f,0), van.rotation * flatRotation);
                else
                {
                    p.y = .035f + ApronLift(p);
                    // Mapped asphalt sits at 50 mm and its paint at 60 mm.
                    if (mappedRoad) p.y = Mathf.Max(p.y, .063f);
                    footprint.SetPositionAndRotation(p, Quaternion.AngleAxis(van.eulerAngles.y, Vector3.up) * flatRotation);
                }
            }

            float target = Mathf.SmoothStep(0, 1, (float)door * 5);
            if (snap) glow = target;
            else if (!paused)
                glow = Mathf.MoveTowards(glow, target, dt * (target > glow ? 6 : 1.3f));
            bool on = glow > .001f && (camera.position - van.position).sqrMagnitude < 36;
            if (courtesy.enabled != on) courtesy.enabled = on;
            if (!on) return;
            courtesy.transform.SetPositionAndRotation(van.TransformPoint(-.074f, 1.6f, .54f),
                van.rotation * Quaternion.LookRotation(new Vector3(-.44f, -1, .12f)));
            courtesy.intensity = .095f * glow;
        }

        public void Dispose()
        {
            daylight.Dispose();
            if (footprint != null)
            {
                footprint.localPosition = originalPosition;
                footprint.localRotation = originalRotation;
            }
            if (courtesy != null) Object.Destroy(courtesy.gameObject);
        }

        internal static Light EntrySky(Transform hall)
        {
            // Soft return from the pale driveway on the underside of the
            // porch. Its cone ends at the jamb so the closed door stays dark.
            var porch = Spot(hall, "Entry · porch bounce", new Color(.92f,.95f,1), 2.82f, 112);
            porch.transform.localPosition = new Vector3(10.93f, 2.34f, -11);
            porch.transform.localRotation = Quaternion.LookRotation(new Vector3(1,-.74f,0));
            porch.intensity = .98f;

            // A small patch of cool skylight through the door. Start on the
            // inside of the jamb and aim away from the porch towards the rug.
            var light = Spot(hall, "Entry · daylight", new Color(.79f, .9f, 1), 3.6f, 104);
            light.transform.localPosition = new Vector3(13.47f, 1.98f, -11);
            light.transform.localRotation = Quaternion.LookRotation(new Vector3(1, -.82f, 0));
            light.intensity = .34f;
            return light;
        }

        // Two repeatable, mipmapped albedo tiles for the entry's metre-scale
        // UVs. The relief of the neighbouring scanned materials is unchanged.
        internal static Texture2D Grain(bool cloth)
        {
            const int size = 128;
            var pixels = new Color32[size * size];
            var rng = new System.Random(cloth ? 378 : 961);
            for (int y = 0; y < size; y++)
            {
                float t = y * (2 * Mathf.PI / size);
                float bend = .52f * Mathf.Sin(t) + .12f * Mathf.Sin(3*t);
                for (int x = 0; x < size; x++)
                {
                    float phase = x * (2 * Mathf.PI / size) + bend * .06f;
                    float thread = ((x / 4 + y / 4) & 1) == 0 ? x % 4 : y % 4;
                    float shade = cloth ? 223 + 17 * Mathf.Sin(thread * Mathf.PI * .5f)
                        : 232 + 7 * Mathf.Sin(9 * phase) + 5 * Mathf.Sin(24 * phase) + 4 * Mathf.Sin(47 * phase);
                    byte value = (byte)(shade + rng.Next(-7, 8));
                    pixels[y * size + x] = new Color32(value, value, value, 255);
                }
            }
            var map = new Texture2D(size, size, TextureFormat.RGBA32, true)
                {name = cloth ? "Entry · woven cotton" : "Entry · open grain", anisoLevel = 4};
            map.SetPixels32(pixels);
            map.Apply(true, true);
            return map;
        }

        // Geometry stays attached to the real lamps and supports. Share one
        // stereo-safe shader across the house and the garden department.
        private sealed class LightCards
        {
            public readonly Material material;
            private readonly List<Mesh> meshes;
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<int> triangles = new List<int>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<Color> colors = new List<Color>();

            public LightCards(List<Mesh> meshes, string name)
            {
                this.meshes = meshes;
                var shader = Resources.Load<Shader>("TownDriveLightPass");
                if (shader != null && shader.isSupported) material = new Material(shader) { name = name };
            }

            public void Quad(Vector3 p, Vector3 a, Vector3 b, Color data)
            {
                int i = vertices.Count;
                vertices.Add(p-a-b); vertices.Add(p+a-b); vertices.Add(p+a+b); vertices.Add(p-a+b);
                uv.Add(new Vector2(-1,-1)); uv.Add(new Vector2(1,-1));
                uv.Add(new Vector2(1,1)); uv.Add(new Vector2(-1,1));
                for (int k = 0; k < 4; k++) colors.Add(data);
                triangles.Add(i); triangles.Add(i+1); triangles.Add(i+2);
                triangles.Add(i); triangles.Add(i+2); triangles.Add(i+3);
            }

            public void Submit(Transform parent, string name)
            {
                var mesh = new Mesh { name = name };
                meshes.Add(mesh);
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                vertices.Clear(); uv.Clear(); colors.Clear(); triangles.Clear();
            }

            // Widths include the soft edge. Keep these just above tile and
            // below the runner, mat and threshold, so opaque objects occlude them.
            public void Contact(float x, float z, float w, float d, float opacity, bool garden = false)
            {
                int first = vertices.Count;
                Quad(new Vector3(x, garden ? .002f : .252f, z), Vector3.right * (.5f*w), Vector3.forward * (.5f*d),
                    new Color(0, 0, 0, opacity));
                if (garden) return;
                // Clip to the surface, preserving the falloff at the cut.
                // In particular the front posts sit right on the porch edge.
                for (int i = first; i < first + 4; i++)
                {
                    Vector3 point = vertices[i];
                    point.x = Mathf.Max(point.x, 10.74f);
                    point.z = x < 13.4f ? Mathf.Clamp(point.z, -12.75f, -9.25f)
                        : Mathf.Clamp(point.z, -12.205f, -9.735f);
                    vertices[i] = point;
                    uv[i] = new Vector2((point.x - x)*2/w, (point.z - z)*2/d);
                }
            }
        }

        internal static Material FitEntry(Transform hall, Transform hinge, List<Mesh> meshes)
        {
            var batch = new LightCards(meshes, "Entry · contacts and glass");
            if (batch.material == null) return null;
            void Contact(float x, float z, float w, float d, float opacity)
                => batch.Contact(x, z, w, d, opacity);
            Contact(16.45f, -11.97f, 2.32f, 1.06f, .26f);
            Contact(17.90f, -9.99f, 2.34f, 1.1f, .24f);
            Contact(14.08f, -9.985f, .72f, .72f, .4f);
            Contact(13.34f, -11, .71f, 1.9f, .2f);
            Contact(12.63f, -11, 1.16f, 1.68f, .19f);
            for (int side = -1; side <= 1; side += 2)
            {
                Contact(11.09f, -11 + 1.52f*side, .87f, .87f, .34f);
                Contact(17.9f + .73f*side, -9.99f, .35f, .78f, .32f);
                Contact(17.85f, -10.97f + 1.21f*side, 9.15f, .44f, .22f);
                for (int leg = -1; leg <= 1; leg += 2)
                    Contact(16.45f + .735f*side, -11.97f + .154f*leg, .25f, .25f, .42f);
            }
            // Align the warm lens faces under the three existing brass trims.
            for (int i = 0; i < 3; i++)
                batch.Quad(new Vector3(15.4f + 1.6f*i, 3.102f, -11), Vector3.right*.11f,
                    Vector3.forward*.11f, new Color(0, 1, 0, .91f));
            batch.Submit(hall, "Entry · floor contacts");

            // One pane at the centre of the mortise. The red vertex channel
            // distinguishes the pane from the floor quads in the shared shader.
            batch.Quad(new Vector3(0, 1.68f, -.646f), Vector3.up * .465f, Vector3.forward * .425f, Color.red);
            batch.Submit(hinge, "Entry · clear glass");
            return batch.material;
        }

        internal static Material FitGarden(Transform room, List<Mesh> meshes)
        {
            var batch = new LightCards(meshes, "Nursery · shade and strips");
            if (batch.material == null) return null;
            void Shade(float x, float z, float w, float d, float opacity)
                => batch.Contact(x, z, w, d, opacity, true);

            // Keep the real moving sun/shade boundaries cast by the open
            // canopy. Block only the ambient fill directly under the benches.
            for (int side = -1; side <= 1; side += 2)
            {
                float bench = side * 2.86f;
                for (int i = 0; i < 4; i++)
                {
                    float z = 3.5f + i * 3.28f;
                    Shade(bench, z, 2.76f, 4.42f, .30f);
                    Shade(bench, z - 1.12f, 2.08f, .86f, .43f);
                    Shade(bench, z + 1.12f, 2.08f, .86f, .43f);
                }
                Shade(side * 2.86f, 19.24f, .87f, .82f, .44f);
                Shade(side * 3.36f, 20.05f, 1.76f, 1.7f, .35f);
                for (int i = 0; i < 6; i++)
                {
                    float z = (float)DriveGarden.FragmentZ + (i - 3.5f)*3;
                    Shade(side * 2.02f, z, .80f, .75f, .45f);
                    if (i < 5)
                        Shade(side * 2.67f, z + 1.5f, 2.57f, 4.52f, .47f);

                    // The six pairs of tubes are already modelled in Building.
                    // Add a luminous face underneath each of their diffusers.
                    batch.Quad(new Vector3(side * 1.28f, 5.439f, 21.05f + i*3.49f),
                        Vector3.right*.139f, Vector3.forward*1.14f, new Color(0, 1, 1, .94f));
                }
            }
            Shade(-2.8f, 18.36f, 1.62f, 2.78f, .32f);
            batch.Submit(room, "Nursery · footings and lamp faces");
            return batch.material;
        }
    }
}
