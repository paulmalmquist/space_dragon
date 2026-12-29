using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    // The SALVO e04 gunship supplies the armoured carrier's outer skin. Keep its
    // three authored mesh levels and painted UVs. The boarding fittings live
    // in metres, independent of the source hull and the actor's docking rig.
    internal sealed class BoardingTripoShell
    {
        public bool Ready { get; private set; }
        readonly List<Object> owned = new List<Object>();
        readonly List<Renderer> replaced = new List<Renderer>();
        const int Seal = 0, Hull = 1, Steel = 2, Brass = 3, Amber = 4, Cyan = 5, Heat = 6;
        const int Slots = 7;

        T Own<T>(T asset) where T : Object { owned.Add(asset); return asset; }

        internal BoardingTripoShell(Transform craftRoot, Material lit, TripoHullLibrary library)
        {
            if (OrbitDetail.Legacy) return;
            try
            {
                // This runs before enemy setup. Prepare() is idempotent. The
                // encounter owns all three meshes and the shared paint texture.
                library.Prepare();
                var carrier = Own(library.Create(EnemyRole.Gunship));
                carrier.name = "Tripo e04 / armoured carrier";
                carrier.transform.SetParent(craftRoot, false);
                var group = carrier.GetComponent<LODGroup>();
                var levels = group.GetLODs();
                Bounds b = levels[0].renderers[0].GetComponent<MeshFilter>().sharedMesh.bounds;
                // e04 is authored pointing down -Z. Keep the engine at z=-30,
                // both turrets outboard and the bottom of the shell above -6.5.
                Vector3 scale = new Vector3(13.1f / b.size.x, 11.4f / b.size.y, 62f / b.size.z);
                Quaternion heading = Quaternion.Euler(0, 180, 0);
                Vector3 offset = Vector3.down * .4f - heading * Vector3.Scale(b.center, scale);
                // Remove the stock fighter's saddle from this instance only.
                var close = levels[0].renderers;
                for (int i = 1; i < close.Length; i++) close[i].gameObject.SetActive(false);
                for (int i = 0; i < levels.Length; i++)
                {
                    var skin = levels[i].renderers[0];
                    skin.transform.localScale = scale;
                    skin.transform.localRotation = heading;
                    skin.transform.localPosition = offset;
                    levels[i] = new LOD(i == 0 ? .23f : i == 1 ? .082f : 0f, new[] { skin });
                }
                Material paint = Trim(lit);
                var mounts = new Rings();
                Reactor(mounts);
                for (int s = -1; s <= 1; s += 2)
                {
                    var side = s < 0 ? "port" : "starboard";
                    var outboard = Vector3.right * s;
                    mounts.Spin(new Vector3(3.1f*s, 2, -2), outboard, 10,
                        (0, 2.0f, Hull), (2, 1.9f, Hull), (2.4f, 1.64f, Steel), (3.5f, 1.5f, Seal), (3.5f, 0, Hull));
                    mounts.Spin(new Vector3(1.8f*s, 1.4f, 12), new Vector3(.62f*s, 1, 0), 10,
                        (0, 2.2f, Hull), (3.2f, 1.7f, Hull), (3.5f, 1.7f, Brass), (4.5f, 1.5f, Seal), (4.5f, 0, Hull));
                    Replace(craftRoot.Find("shield-" + side), Shield(), paint);
                    Replace(craftRoot.Find("turret-" + side), Turret(outboard), paint);
                }
                Replace(craftRoot.Find("engine"), Engine(), paint);
                Replace(craftRoot.Find("heart"), Core(), paint);
                // The machined trims use a single atlas and a single draw on
                // the two closer LODs. Leave hardpoints visible at all ranges.
                var keel = Draw(carrier.transform, "Ventral service collar", mounts, paint);
                for (int i = 0; i < 2; ++i)
                    levels[i] = new LOD(levels[i].screenRelativeTransitionHeight, new[] { levels[i].renderers[0], keel });
                group.SetLODs(levels);
                group.RecalculateBounds();
                Ready = true;
            }
            catch (System.Exception e)
            {
                Release();
                Debug.LogWarning("Boarding carrier kept the stock hull: " + e.Message);
            }
        }

        // Each fitting is parented directly to the original target transform.
        // Destroying the subsystem takes its visual with it. Undo primitive scale
        // on the child, leaving all positions and hit radii untouched.
        void Replace(Transform host, Rings part, Material paint)
        {
            var old = host.GetComponent<Renderer>();
            var view = Draw(host, host.name + " / casing", part, paint);
            var s = host.localScale;
            view.transform.localScale = new Vector3(1 / s.x, 1 / s.y, 1 / s.z);
            replaced.Add(old);
            old.enabled = false;
        }

        MeshRenderer Draw(Transform parent, string label, Rings part, Material paint)
        {
            var go = Own(new GameObject(label));
            go.transform.SetParent(parent, false);
            var mesh = Own(new Mesh { name = label });
            mesh.SetVertices(part.vertices);
            mesh.SetUVs(0, part.uv);
            mesh.SetTriangles(part.tris, 0);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = paint;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        Material Trim(Material lit)
        {
            var baseMap = Own(new Texture2D(Slots, 1, TextureFormat.RGBA32, false, true));
            var glow = Own(new Texture2D(Slots, 1, TextureFormat.RGBA32, false, true));
            baseMap.filterMode = glow.filterMode = FilterMode.Point;
            var swatches = new[] {
                new Color(.012f, .021f, .038f), new Color(.065f,.097f,.15f), new Color(.31f,.39f,.48f),
                new Color(.54f,.29f,.073f), new Color(1,.38f,.03f), new Color(.08f,.75f,1), new Color(1,.092f,.024f)
            };
            for (int i = 0; i < Slots; i++)
            {
                baseMap.SetPixel(i, 0, swatches[i]);
                glow.SetPixel(i, 0, swatches[i] * (i < Amber ? .078f : 1));
            }
            baseMap.Apply(false, true);
            glow.Apply(false, true);
            var paint = Own(new Material(lit) { name = "Carrier machining", shaderKeywords = System.Array.Empty<string>() });
            foreach (var key in paint.GetTexturePropertyNames()) paint.SetTexture(key, null);
            paint.SetTexture("_BaseMap", baseMap);
            paint.SetTextureScale("_BaseMap", Vector2.one);
            paint.SetTextureOffset("_BaseMap", Vector2.zero);
            paint.SetColor("_BaseColor", Color.white);
            paint.SetFloat("_Metallic", .58f);
            paint.SetFloat("_Smoothness", .51f);
            paint.SetTexture("_EmissionMap", glow);
            paint.SetColor("_EmissionColor", Color.white * 1.95f);
            paint.EnableKeyword("_EMISSION");
            return paint;
        }

        static void Reactor(Rings r)
        {
            // z=3 is the weak spot's centre. The last lip nests just outside
            // the plate housing. Everything ends above the visitor's workspace.
            Vector3 centre = new Vector3(0, -2, 3);
            r.Spin(centre, Vector3.down, 16, (0,4.3f,Hull), (1,5.02f,Steel),
                (2.3f,5.02f,Hull), (2.52f,4.88f,Brass), (2.64f,4.88f,Amber),
                (2.85f,4.68f,Hull), (3.8f,4.68f,Seal), (4.1f,4.5f,Steel),
                (4.25f,4.5f,Hull), (4.25f,4.23f,Brass), (4.25f,3.84f,Seal),
                (4.25f,3.54f,Steel), (3.32f,3.54f,Hull));
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8;
                var radial = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                var mount = centre + radial * 4.03f;
                r.Spin(mount, Vector3.down, 6, (4.19f,.19f,Seal), (4.34f,.19f,Steel),
                    (4.39f,.15f,Brass), (4.39f,.09f,Steel), (4.39f,0,i%4 == 0 ? Amber : Seal));
                r.Spin(centre + radial * 4.72f, Vector3.down, 6,
                    (2.48f,.26f,Seal), (3.61f,.22f,Brass), (3.82f,.19f,Steel), (3.82f,0,Seal));
            }
        }

        static Rings Core()
        {
            // The gold target sits inside the armoured collar. Separate
            // concentric windings stay visible between the escaping droplets.
            var r = new Rings();
            r.Spin(Vector3.zero, Vector3.down, 40,
                (-.24f, 2.81f, Seal), (1.83f, 2.81f, Hull), (2.15f, 2.68f, Brass),
                (2.15f, 2.51f, Amber), (2.09f, 2.44f, Steel), (2.09f, 1.98f, Seal),
                (2.41f, 1.91f, Brass), (2.45f, 1.72f, Amber), (2.31f, 1.62f, Brass),
                (2.44f, 1.38f, Hull), (2.54f, 1.25f, Steel), (2.53f, 1.09f, Seal),
                (2.65f, .97f, Amber), (2.71f, .87f, Brass), (2.78f, .52f, Amber), (2.8f, 0, Amber));
            for (int i = 0; i < 18; i++)
            {
                float a = i * Mathf.PI / 9;
                var p = new Vector3(Mathf.Cos(a) * 2.21f, 0, Mathf.Sin(a) * 2.21f);
                r.Spin(p, Vector3.down, 8, (2.09f, .18f, Seal), (2.29f, .17f, Brass),
                    (2.32f, .13f, Steel), (2.29f, 0, i % 3 == 0 ? Amber : Heat));
            }
            return r;
        }

        static Rings Turret(Vector3 axis)
        {
            var r = new Rings();
            r.Spin(Vector3.zero, axis, 12, (-1.35f,1.52f,Seal), (-.55f,2.12f,Hull),
                (.42f,2.12f,Brass), (.61f,1.94f,Steel), (.64f,1.76f,Amber),
                (1.2f,1.52f,Hull), (1.2f,0,Seal));
            for (int s = -1; s <= 1; s += 2)
                r.Spin(Vector3.up * (s * .64f), axis, 10, (1.14f,.51f,Seal), (1.56f,.51f,Steel),
                    (1.64f,.36f,Hull), (2.16f,.36f,Brass), (2.24f,.28f,Steel), (2.24f,.2f,Amber), (2.1f,0,Seal));
            return r;
        }

        static Rings Shield()
        {
            var r = new Rings();
            r.Spin(Vector3.zero, Vector3.up, 12, (-1.7f,0,Hull), (-1.3f,1.55f,Hull),
                (-.65f,2.1f,Steel), (-.39f,2.1f,Seal), (-.18f,2.1f,Cyan), (.17f,2.1f,Hull),
                (.44f,1.95f,Steel), (.49f,1.66f,Seal), (1.43f,1.15f,Cyan), (1.84f,.65f,Hull), (1.84f,0,Cyan));
            return r;
        }

        static Rings Engine()
        {
            var r = new Rings();
            r.Spin(Vector3.zero, Vector3.back, 20, (-3.8f,3.15f,Hull), (-1,4.1f,Hull),
                (.42f,4.1f,Brass), (.57f,4f,Heat), (1.8f,3.55f,Seal), (2.5f,3.12f,Steel),
                (2.5f,2.87f,Brass), (2.15f,2.62f,Seal), (2.15f,2.46f,Amber), (1.34f,2.1f,Hull),
                (1.34f,1.46f,Heat), (1.62f,1.38f,Steel), (1.62f,0,Amber));
            return r;
        }

        sealed class Rings
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<int> tris = new List<int>();
            public readonly List<Vector2> uv = new List<Vector2>();

            // Revolve a hard-edged axial section. Each step carries the atlas
            // column for the preceding band. Apex rings omit the collapsed face.
            public void Spin(Vector3 centre, Vector3 axis, int sides, params (float y, float r, int slot)[] steps)
            {
                Quaternion rotation = Quaternion.FromToRotation(Vector3.up, axis.normalized);
                for (int i = 0; i < sides; i++)
                {
                    float a = 2 * Mathf.PI * i / sides, b = 2 * Mathf.PI * ((i+1)%sides) / sides;
                    Vector3 from = rotation * new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Vector3 to = rotation * new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                    Vector3 up = rotation * Vector3.up;
                    for (int k = 1; k < steps.Length; k++)
                    {
                        var start = steps[k-1];
                        var end = steps[k];
                        int v = vertices.Count;
                        vertices.Add(centre + from * start.r + up * start.y);
                        vertices.Add(centre + from * end.r + up * end.y);
                        vertices.Add(centre + to * end.r + up * end.y);
                        vertices.Add(centre + to * start.r + up * start.y);
                        for (int j = 0; j < 4; j++) uv.Add(new Vector2((end.slot + .5f) / Slots, .5f));
                        if (end.r > 0) { tris.Add(v); tris.Add(v+1); tris.Add(v+2); }
                        if (start.r > 0) { tris.Add(v); tris.Add(v+2); tris.Add(v+3); }
                    }
                }
            }
        }

        public void Release()
        {
            foreach (var renderer in replaced) if (renderer != null) renderer.enabled = true;
            foreach (var item in owned)
            {
                if (item == null) continue;
                if (Application.isPlaying) Object.Destroy(item);
                else Object.DestroyImmediate(item);
            }
            replaced.Clear();
            owned.Clear();
            Ready = false;
        }
    }
}
