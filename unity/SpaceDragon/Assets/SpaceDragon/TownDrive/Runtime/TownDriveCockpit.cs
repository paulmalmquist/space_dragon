using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>Physical trim follows the car or wheel. Display power follows
    /// the two boarding clocks and has no influence on the driving state.</summary>
    internal sealed class TownDriveCockpit : IDisposable
    {
        readonly List<GameObject> details = new List<GameObject>();
        readonly List<GameObject> screens = new List<GameObject>();
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<GameObject> owned = new List<GameObject>();
        readonly Dictionary<int,Vector2> swatches = new Dictionary<int,Vector2>();
        readonly Texture2D atlas;
        readonly Material finish;
        bool? detailed, powered;

        internal bool Ready => meshes.Count == 2 && screens.Count >= 4;
        internal bool Lit => powered == true;

        internal TownDriveCockpit(Transform car, Transform wheel, GameObject speed)
        {
            foreach (Transform node in car.GetComponentsInChildren<Transform>(true))
            {
                string id = node.name;
                if (id.StartsWith("drive.car.cabin-detail",StringComparison.Ordinal) || id == "drive.car.steering-detail")
                    details.Add(node.gameObject);
                if (id == "drive.car.digital-instruments" || id == "drive.car.navigation-screen" ||
                    id == "drive.car.climate-display") screens.Add(node.gameObject);
            }
            if (speed) screens.Add(speed);

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader || !wheel) return;
            try
            {
                atlas = new Texture2D(8,4,TextureFormat.RGBA32,false)
                    { name="Minivan · finishes",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp };
                finish = new Material(shader) {name="Minivan · cockpit trim"};
                finish.SetTexture("_BaseMap",atlas);
                finish.SetFloat("_Smoothness",.36f);
                Fit(car,"Minivan · console and keepsakes",TownDriveCockpitGeometry.Cabin());
                Fit(wheel,"Minivan · wheel controls",TownDriveCockpitGeometry.Wheel());
                atlas.Apply(false,true);
            }
            catch { Dispose(); throw; }
        }

        void Fit(Transform pivot, string name, TownDriveCockpitGeometry shape)
        {
            var vertices = new Vector3[shape.Points.Count];
            var uv = new Vector2[vertices.Length];
            for (int i=0;i<vertices.Length;i++)
            {
                var p=shape.Points[i];
                vertices[i]=new Vector3(p.X,p.Y,p.Z);
                int rgb=shape.Paint[i];
                if (!swatches.TryGetValue(rgb,out uv[i]))
                {
                    int x=swatches.Count%atlas.width, y=swatches.Count/atlas.width;
                    if (y>=atlas.height) throw new InvalidOperationException("Minivan paint atlas is full.");
                    atlas.SetPixel(x,y,new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
                    uv[i]=new Vector2((x+.5f)/atlas.width,(y+.5f)/atlas.height);
                    swatches.Add(rgb,uv[i]);
                }
            }
            var mesh = new Mesh {name=name};
            meshes.Add(mesh);
            mesh.vertices=vertices;
            mesh.uv=uv;
            mesh.SetTriangles(shape.Indices,0);
            mesh.RecalculateNormals();
            var part=new GameObject(name) {layer=pivot.gameObject.layer};
            owned.Add(part); details.Add(part);
            part.transform.SetParent(pivot,false);
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=finish;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }

        internal void Show(bool close, bool on)
        {
            // Keep buttons and the cup well present through the open door.
            // Change only the three display planes and the live speed overlay.
            bool light=close && on;
            if (powered!=light)
            {
                foreach (var screen in screens) screen.SetActive(light);
                powered=light;
            }
            if (detailed==close) return;
            foreach (var part in details) part.SetActive(close);
            detailed=close;
        }

        static void Release(Object value)
        {
            if (!value) return;
            if (Application.isPlaying) Object.Destroy(value);
            else Object.DestroyImmediate(value);
        }

        public void Dispose()
        {
            foreach (var part in owned) Release(part);
            foreach (var mesh in meshes) Release(mesh);
            Release(finish); Release(atlas);
            owned.Clear(); meshes.Clear();
        }
    }
}
