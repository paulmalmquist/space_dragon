using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    // A private, optional set of exterior meshes. The original lot selection,
    // garage/footpath calculations, road clearances and canopy reservations
    // have all finished before this runs. No vendor prefabs or components.
    internal sealed class TownDriveSuburb : IDisposable
    {
        sealed class Model
        {
            public Mesh near, far;
            public Material[] surfaces;
        }

        readonly List<Object> owned = new List<Object>();
        readonly List<Action> restore = new List<Action>();
        sealed class Exterior
        {
            public Model model;
            public float maxScale;
            public Vector2 steps, garage;
        }

        readonly Dictionary<int, Exterior> designs = new Dictionary<int, Exterior>();
        Model hydrant;
        int houses;
        bool street;
        int replacements;

        public static TownDriveSuburb Open(Transform map, TownDriveLawn lawn)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
            if (!map || Array.IndexOf(Environment.GetCommandLineArgs(), "-oldSuburb") >= 0) return null;
            var path = Path.Combine(Application.streamingAssetsPath, "TownDriveLocal", "suburb.bin");
            if (!File.Exists(path)) return null;
            var result = new TownDriveSuburb();
            try
            {
                using var reader = new BinaryReader(File.OpenRead(path));
                if (reader.BaseStream.Length > 24 * 1024 * 1024 || reader.ReadUInt32() != 0x33445341)
                    throw new InvalidDataException("Unexpected neighborhood file");
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader || !shader.isSupported) throw new InvalidOperationException("Missing URP Lit");
                var walls = result.Materials(reader, shader, "Residence", 2);
                var hardware = result.Materials(reader, shader, "Hydrant", 1);
                result.hydrant = result.Read(reader, "Hydrant", hardware);
                int count = Count(reader, 16);
                for (int i = 0; i < count; i++)
                {
                    int id = Count(reader, 17);
                    var exterior = new Exterior
                    {
                        maxScale = reader.ReadSingle(),
                        steps = new Vector2(reader.ReadSingle(), reader.ReadSingle()),
                        garage = new Vector2(reader.ReadSingle(), reader.ReadSingle()),
                        model = result.Read(reader, "House" + id, walls)
                    };
                    if (!(exterior.maxScale > .5f && exterior.maxScale <= 1f &&
                          exterior.steps.sqrMagnitude < 81 && exterior.garage.sqrMagnitude < 81))
                        throw new InvalidDataException("Bad entry points");
                    result.designs.Add(id, exterior);
                }
                result.street = Array.IndexOf(Environment.GetCommandLineArgs(), "-oldStreetProps") < 0;
                result.Fit(reader, map, lawn);
                if (reader.BaseStream.Position != reader.BaseStream.Length)
                    throw new InvalidDataException("Extra neighborhood data");
                Debug.Log($"Town Drive | Suburb fitted {result.houses} houses and {result.replacements - result.houses} mapped hydrants");
                return result;
            }
            catch (Exception e)
            {
                result.Dispose();
                Debug.LogWarning("Town Drive | Original neighborhood retained. " + e.Message);
            }
#endif
            return null;
        }

        T Keep<T>(T value) where T : Object { owned.Add(value); return value; }

        static int Count(BinaryReader r, int limit)
        {
            int n = r.ReadInt32();
            if (n < 1 || n > limit) throw new InvalidDataException("Invalid suburb count");
            return n;
        }

        Texture2D Map(BinaryReader r, string name, bool linear)
        {
            int n = Count(r, 6 * 1024 * 1024);
            var bytes = r.ReadBytes(n);
            var tex = Keep(new Texture2D(2, 2, TextureFormat.RGBA32, true, linear)
                { name = name, filterMode = FilterMode.Trilinear, anisoLevel = 4 });
            if (bytes.Length != n || !tex.LoadImage(bytes, true) || tex.width > 2048 || tex.height > 2048)
                throw new InvalidDataException("Invalid atlas for " + name);
            return tex;
        }

        Material[] Materials(BinaryReader r, Shader shader, string name, int parts)
        {
            var surfaces = new Material[parts];
            for (int i = 0; i < parts; i++)
            {
                string label = "TownDrive.Suburb." + name + i;
                var mat = Keep(new Material(shader) { name = label, enableInstancing = true });
                mat.SetTexture("_BaseMap", Map(r, label + ".colour", false));
                mat.SetTexture("_BumpMap", Map(r, label + ".normal", true));
                mat.SetTexture("_OcclusionMap", Map(r, label + ".occlusion", true));
                mat.SetTexture("_MetallicGlossMap", Map(r, label + ".finish", true));
                mat.SetFloat("_Smoothness", .65f);
                mat.SetFloat("_OcclusionStrength", .7f);
                mat.EnableKeyword("_NORMALMAP");
                mat.EnableKeyword("_OCCLUSIONMAP");
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                surfaces[i] = mat;
            }
            return surfaces;
        }

        Model Read(BinaryReader r, string name, Material[] surfaces)
        {
            int parts = Count(r, surfaces.Length);
            var model = new Model { surfaces = parts == surfaces.Length ? surfaces : new[] { surfaces[0] } };
            model.near = MeshLevel(r, name + ".near", parts);
            model.far = MeshLevel(r, name + ".far", parts);
            return model;
        }

        Mesh MeshLevel(BinaryReader r, string name, int parts)
        {
            int count = Count(r, 65535);
            Vector3 Point() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            var positions = new Vector3[count];
            var normals = new Vector3[count];
            var uv = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                positions[i] = Point();
                normals[i] = Point();
                uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                if (!(positions[i].sqrMagnitude < 320 && Mathf.Abs(normals[i].sqrMagnitude - 1) < .001f &&
                      uv[i].sqrMagnitude < 100))
                    throw new InvalidDataException("Invalid vertex in " + name);
            }
            var mesh = Keep(new Mesh { name = "TownDrive.Suburb." + name });
            mesh.vertices = positions;
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.subMeshCount = parts;
            for (int i = 0; i < parts; i++)
            {
                int length = Count(r, 60000);
                if (length % 3 != 0) throw new InvalidDataException("Invalid face count");
                var index = new int[length];
                for (int j = 0; j < index.Length; j++)
                {
                    index[j] = r.ReadUInt16();
                    if (index[j] >= count) throw new InvalidDataException("Invalid face index");
                }
                mesh.SetTriangles(index, i);
            }
            mesh.RecalculateTangents();
            mesh.UploadMeshData(true);
            return mesh;
        }

        void Fit(BinaryReader reader, Transform map, TownDriveLawn lawn)
        {
            // A different kit, shifted lot, different scan, or disabled house
            // stays as authored. No new roots and no reroll of the original picks.
            var kit = Object.FindAnyObjectByType<TownDriveHouseKit>();
            var lots = !TownDriveHouseKit.OldHouses && kit && kit.gameObject.scene == map.gameObject.scene
                ? kit.lotHouses : null;
            Material concrete = null;
            if (lots)
                foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                    if (m.name == "drive.pbr.concrete.surface-art") { concrete = m; break; }
            int count = Count(reader, 83);
            var used = new HashSet<int>();
            for (int i = 0; i < count; i++)
            {
                int id = reader.ReadInt32(), variant = Count(reader, 99);
                var design = designs[Count(reader, 17)];
                var position = new Vector3(reader.ReadSingle(), .16f, reader.ReadSingle());
                float yaw = reader.ReadSingle(), width = reader.ReadSingle(), depth = reader.ReadSingle();
                if (id < 0 || id >= 83 || !used.Add(id) || !(width > 14 && width < 17 && depth > 11 && depth < 14 &&
                    position.sqrMagnitude < 250000 && Mathf.Abs(yaw) < 7))
                    throw new InvalidDataException("Invalid neighborhood site");
                if (!lots || !concrete) continue;
                var lot = lots.transform.Find($"TownDrive.House.{id:D2}.tripo-h{variant:D2}");
                var size = new Vector3(width / 15.65f, 1, depth / 12.25f);
                if (!lot || (lot.localPosition - position).sqrMagnitude > .000001f ||
                    (lot.localScale - size).sqrMagnitude > .000001f ||
                    Quaternion.Angle(lot.localRotation, Quaternion.Euler(0,yaw * Mathf.Rad2Deg,0)) > .05f) continue;
                var bounds = design.model.near.bounds.size;
                float scale = Mathf.Min(design.maxScale, (width - .04f) / bounds.x, (depth - .8f) / bounds.z);
                if (scale < .70f || bounds.y * scale > 9.5f) continue;
                if (Replace(lot, design.model, scale))
                {
                    JoinEntrance(lot, concrete, width, depth, design.steps * scale, design.garage * scale,
                        lawn != null && lawn.HasGrade(lot));
                    houses++;
                }
            }
            if (!street) return;
            foreach (Transform root in map)
            {
                if (root.name == "TownDrive.Tripo.hydrant") Replace(root, hydrant);
            }
        }

        bool Replace(Transform root, Model model, float scale = 0)
        {
            var group = root.GetComponent<LODGroup>();
            if (!group || root.childCount != 2) return false;
            var near = root.GetChild(0);
            var far = root.GetChild(1);
            var n = near.GetComponent<MeshFilter>();
            var f = far.GetComponent<MeshFilter>();
            var a = near.GetComponent<MeshRenderer>();
            var b = far.GetComponent<MeshRenderer>();
            if (!n || !f || !a || !b || a.isPartOfStaticBatch || b.isPartOfStaticBatch) return false;
            var n0 = n.sharedMesh; var f0 = f.sharedMesh;
            var m0 = a.sharedMaterials; var m1 = b.sharedMaterials;
            var nearScale = near.localScale; var farScale = far.localScale;
            var nearAt = near.localPosition; var farAt = far.localPosition;
            var point = group.localReferencePoint;
            float size = group.size;
            restore.Add(() => {
                if (!group || !n || !f || !a || !b) return;
                near.localScale = nearScale; far.localScale = farScale;
                near.localPosition = nearAt; far.localPosition = farAt;
                n.sharedMesh = n0; f.sharedMesh = f0;
                a.sharedMaterials = m0; b.sharedMaterials = m1;
                group.localReferencePoint = point; group.size = size;
            });
            if (scale > 0)
            {
                // Only the two render children compensate for the kit dimensions.
                var s = root.localScale;
                near.localScale = far.localScale = new Vector3(scale/s.x, scale, scale/s.z);
                near.localPosition = far.localPosition = Vector3.up * (.01f - root.localPosition.y);
            }
            n.sharedMesh = model.near; f.sharedMesh = model.far;
            a.sharedMaterials = b.sharedMaterials = model.surfaces;
            group.RecalculateBounds();
            replacements++;
            return true;
        }

        // Match the three existing surfaces in the compact neighborhood
        // mesh. Coordinates are metres from the lot centre toward the street.
        void JoinEntrance(Transform lot, Material concrete, float width, float depth,
            Vector2 steps, Vector2 garage, bool graded)
        {
            float front = depth * .5f;
            float landing = -.29f * width + 2.9f;
            float driveway = .27f * width;
            float start = garage.y > 0 ? garage.y - .025f : front - .32f;
            float lip = front + 4.27f;
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var faces = new List<int>();
            void Panel(float left, float right, float endLeft, float endRight, float start, float end,
                float startY = .198f, float endY = .198f, bool linkLanding = false)
            {
                int i = points.Count;
                void Corner(float x, float depth, float height)
                {
                    if (linkLanding && !graded)
                        height = Mathf.Lerp(height, .252f, Mathf.InverseLerp(0,landing,x));
                    points.Add(new Vector3(x / lot.localScale.x, height - lot.localPosition.y, -depth / lot.localScale.z));
                    uv.Add(new Vector2(x, depth) * .29f);
                }
                Corner(left,start,startY); Corner(right,start,startY);
                Corner(endRight,end,endY); Corner(endLeft,end,endY);
                faces.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
                for (int j = 0; j < 4; j++)
                {
                    int k = points.Count;
                    Vector3 a = points[i+j], b = points[i+(j+1)%4];
                    points.Add(b); points.Add(a);
                    points.Add(a - Vector3.up * .16f); points.Add(b - Vector3.up * .16f);
                    float width = (a-b).magnitude * .29f;
                    uv.AddRange(new[]{Vector2.zero, new Vector2(width,0), new Vector2(width,.05f), new Vector2(0,.05f)});
                    faces.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
                }
            }
            float right = driveway + 2.88f;
            float left = driveway - 2.88f;
            float split = 2.76f;
            float cross = front + .02f, end = front + 1.36f;
            float stepLeft = steps.x - .72f, stepRight = steps.x + .72f;
            float padLeft = Mathf.Min(landing, stepLeft);
            float bayLeft = garage.y > 0 ? garage.x - 1.87f : split;
            float bayRight = garage.y > 0 ? Mathf.Min(right, garage.x + 1.87f) : right;
            // Join the steps and garage to the crown of the existing drive.
            Panel(bayLeft, bayRight, split, right, start, front-.27f, garage.y > 0 ? .038f : .198f);
            Panel(stepLeft,stepRight,stepLeft,stepRight,steps.y-.04f,front-.27f,.038f);
            Panel(stepLeft,stepRight,stepLeft,stepRight,front-.27f,cross,linkLanding:true);
            Panel(padLeft,split,padLeft,split,cross,end,linkLanding:true);
            Panel(split,right,split,right,front-.27f,end);
            if (graded)
            {
                // Let the new sloping pavement carry the approach. Continuing
                // the old horizontal plinth would cover the curved sidewalk.
                Panel(split,right,left,right,end,front+1.76f,.198f,.184f);
            }
            else
            {
                Panel(split,right,left,right,end,lip);
                Panel(left,right,left,right,lip,lip+.42f,.198f,.074f);
                float foot = -.29f * width;
                Panel(foot-.72f,foot+.72f,foot-.72f,foot+.72f,front+3.18f,lip,.254f,.198f);
                Panel(foot-.72f,foot+.72f,foot-.72f,foot+.72f,lip,lip+.42f,.198f,.134f);
            }
            var mesh = Keep(new Mesh { name = "TownDrive.Suburb.Apron" });
            mesh.SetVertices(points); mesh.SetUVs(0,uv); mesh.SetTriangles(faces,0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.UploadMeshData(true);
            var apron = Keep(new GameObject(mesh.name));
            apron.transform.SetParent(lot,false);
            apron.AddComponent<MeshFilter>().sharedMesh = mesh;
            var surface = apron.AddComponent<MeshRenderer>();
            surface.sharedMaterial = concrete;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            var group = apron.AddComponent<LODGroup>();
            group.SetLODs(new[]{new LOD(.035f,new Renderer[]{surface})});
            group.RecalculateBounds();
        }

        public GameObject Hydrant(Transform parent, Vector3 at, Vector3 front)
        {
            if (!street) return null;
            var prop = new GameObject("Suburb.Hydrant");
            prop.transform.SetParent(parent, false);
            prop.transform.localPosition = at;
            prop.transform.localRotation = Quaternion.LookRotation(-front, Vector3.up);
            LOD Level(Mesh mesh, float cutoff, ShadowCastingMode shadows)
            {
                var layer = new GameObject(mesh.name);
                layer.transform.SetParent(prop.transform, false);
                layer.AddComponent<MeshFilter>().sharedMesh = mesh;
                var surface = layer.AddComponent<MeshRenderer>();
                surface.sharedMaterials = hydrant.surfaces;
                surface.shadowCastingMode = shadows;
                return new LOD(cutoff, new Renderer[]{surface});
            }
            var lod = prop.AddComponent<LODGroup>();
            lod.SetLODs(new[] { Level(hydrant.near,.055f,ShadowCastingMode.On), Level(hydrant.far,.008f,ShadowCastingMode.Off) });
            lod.RecalculateBounds();
            return prop;
        }

        public void Dispose()
        {
            foreach (var apply in restore) apply();
            restore.Clear();
            foreach (var value in owned)
                if (value) { if (Application.isPlaying) Object.Destroy(value); else Object.DestroyImmediate(value); }
            owned.Clear();
        }
    }
}
