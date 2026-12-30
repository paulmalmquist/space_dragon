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
        Model house, hydrant;
        bool street;
        int replacements;

        public static TownDriveSuburb Open(Transform map)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
            if (!map || Array.IndexOf(Environment.GetCommandLineArgs(), "-oldSuburb") >= 0) return null;
            var path = Path.Combine(Application.streamingAssetsPath, "TownDriveLocal", "suburb.bin");
            if (!File.Exists(path)) return null;
            var result = new TownDriveSuburb();
            try
            {
                using var reader = new BinaryReader(File.OpenRead(path));
                if (reader.BaseStream.Length > 24 * 1024 * 1024 || reader.ReadUInt32() != 0x32445341)
                    throw new InvalidDataException("Unexpected neighborhood file");
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader || !shader.isSupported) throw new InvalidOperationException("Missing URP Lit");
                result.house = result.Read(reader, shader, "Porch", 2);
                result.hydrant = result.Read(reader, shader, "Hydrant", 1);
                if (reader.BaseStream.Position != reader.BaseStream.Length)
                    throw new InvalidDataException("Extra neighborhood data");
                result.street = Array.IndexOf(Environment.GetCommandLineArgs(), "-oldStreetProps") < 0;
                result.Fit(map);
                Debug.Log($"Town Drive | Suburb fitted {result.replacements} existing groups");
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

        Model Read(BinaryReader r, Shader shader, string name, int parts)
        {
            if (r.ReadInt32() != parts) throw new InvalidDataException(name + " material count");
            var model = new Model { surfaces = new Material[parts] };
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
                model.surfaces[i] = mat;
            }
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
                if (!(positions[i].sqrMagnitude < 250 && Mathf.Abs(normals[i].sqrMagnitude - 1) < .001f &&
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

        void Fit(Transform map)
        {
            // Match the existing site AND variant. A different generated town
            // keeps its original pick, even if the same index is reused.
            var kit = Object.FindAnyObjectByType<TownDriveHouseKit>();
            if (!TownDriveHouseKit.OldHouses && kit && kit.gameObject.scene == map.gameObject.scene && kit.lotHouses)
            {
                var lot = kit.lotHouses.transform.Find("TownDrive.House.04.tripo-h03");
                if (lot && (lot.localPosition - new Vector3(-59.65285f,.16f,-51.81491f)).sqrMagnitude < .000001f &&
                    (lot.localScale - new Vector3(.9902f,1,.9607f)).sqrMagnitude < .000001f &&
                    Quaternion.Angle(lot.localRotation, Quaternion.Euler(0, 3.0476417f * Mathf.Rad2Deg, 0)) < .05f)
                    Replace(lot, house);
            }
            if (!street) return;
            foreach (Transform root in map)
            {
                if (root.name == "TownDrive.Tripo.hydrant") Replace(root, hydrant);
            }
        }

        void Replace(Transform root, Model model)
        {
            var group = root.GetComponent<LODGroup>();
            if (!group || root.childCount != 2) return;
            var near = root.GetChild(0);
            var far = root.GetChild(1);
            var n = near.GetComponent<MeshFilter>();
            var f = far.GetComponent<MeshFilter>();
            var a = near.GetComponent<MeshRenderer>();
            var b = far.GetComponent<MeshRenderer>();
            if (!n || !f || !a || !b || a.isPartOfStaticBatch || b.isPartOfStaticBatch) return;
            var n0 = n.sharedMesh; var f0 = f.sharedMesh;
            var m0 = a.sharedMaterials; var m1 = b.sharedMaterials;
            var point = group.localReferencePoint;
            float size = group.size;
            restore.Add(() => {
                if (!group || !n || !f || !a || !b) return;
                n.sharedMesh = n0; f.sharedMesh = f0;
                a.sharedMaterials = m0; b.sharedMaterials = m1;
                group.localReferencePoint = point; group.size = size;
            });
            n.sharedMesh = model.near; f.sharedMesh = model.far;
            a.sharedMaterials = b.sharedMaterials = model.surfaces;
            group.RecalculateBounds();
            replacements++;
            if (model == house) JoinEntrance(root);
        }

        // Finish the lawn-side gap between the fixed driveway and the inset
        // garage. The curb cut, sidewalk and planted bed are existing geometry.
        // Distances are metres in this one site's unscaled frame.
        void JoinEntrance(Transform lot)
        {
            Material concrete = null;
            foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                if (m.name == "drive.pbr.concrete.surface-art") { concrete = m; break; }
            if (!concrete) return;
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var faces = new List<int>();
            void Panel(float left, float right, float endLeft, float endRight, float start, float end)
            {
                int i = points.Count;
                void Corner(float x,float depth)
                {
                    // The existing lawn slab is 18 cm high from 5.634 to 10.134 m.
                    // Blend into its raised landing to the left and down to the sidewalk.
                    float height = Mathf.Lerp(.038f, .198f, Mathf.InverseLerp(2,5.60f,depth));
                    height = Mathf.Lerp(height, .255f, Mathf.InverseLerp(0,-1.594f,x));
                    height = Mathf.Lerp(height, .074f, Mathf.InverseLerp(10.15f,10.57f,depth));
                    points.Add(new Vector3(x / lot.localScale.x, height - lot.localPosition.y, -depth / lot.localScale.z));
                    uv.Add(new Vector2(x, depth) * .29f);
                }
                Corner(left,start); Corner(right,start);
                Corner(endRight,end); Corner(endLeft,end);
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
            Panel(3.14f,6.96f,2.62f,7.06f,1.995f,5.60f);
            Panel(.14f,1.65f,.14f,1.65f,4.98f,5.60f);
            Panel(.14f,2.62f,.14f,2.62f,5.60f,5.90f);
            Panel(-1.596f,.14f,-1.596f,.14f,5.90f,7.25f);
            Panel(.14f,2.62f,.14f,2.62f,5.90f,7.25f);
            Panel(2.62f,7.06f,2.62f,7.06f,5.60f,7.25f);
            Panel(2.62f,7.06f,1.40f,7.06f,7.26f,10.15f);
            Panel(1.40f,7.06f,1.40f,7.06f,10.15f,10.57f);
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
