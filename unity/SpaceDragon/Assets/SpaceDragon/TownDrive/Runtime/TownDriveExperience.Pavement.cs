using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        Material vergeMaterial;
        void InstallPavementWear(DriveRoute route, Texture aggregate)
        {
            if (System.Environment.GetEnvironmentVariable("SD_TOWN_PAVEMENT") == "0") return;
            var shader = Resources.Load<Shader>("PalmettoPavement");
            if (!shader || !shader.isSupported) return;
            if (vergeMaterial) vergeMaterial.SetTexture("_Aggregate",aggregate);
            var paint = new Material(shader);
            mapAssets.Add(paint);
            paint.SetTexture("_Aggregate",aggregate);
            var visited = new HashSet<Vector2Int>();
            var samples = route.Data.samples;
            var points = new List<Vector3>();
            var details = new List<Vector4>();
            var indices = new List<int>();
            void Pair(RouteSample p, float half, float lane)
            {
                for (int side=-1;side<=1;side+=2)
                {
                    points.Add(MapPosition(p,half*side,.073f));
                    details.Add(new Vector4(half*side,(float)p.s,half,lane));
                }
            }
            void Submit()
            {
                if (points.Count==0) return;
                var mesh = new Mesh { name="Asphalt wear" };
                mapAssets.Add(mesh);
                mesh.SetVertices(points); mesh.SetUVs(0,details);
                mesh.SetTriangles(indices,0); mesh.UploadMeshData(true);
                var cell = new GameObject("TownDrive.RoadWeather");
                cell.transform.SetParent(mapRoot,false);
                cell.AddComponent<MeshFilter>().sharedMesh = mesh;
                var layer = cell.AddComponent<MeshRenderer>();
                layer.sharedMaterial = paint;
                layer.shadowCastingMode = ShadowCastingMode.Off;
                var group = cell.AddComponent<LODGroup>();
                group.SetLODs(new[] { new LOD(.085f,new Renderer[] { layer }) });
                group.localReferencePoint = mesh.bounds.center;
                group.size = 10;
                points.Clear(); details.Clear(); indices.Clear();
            }
            double end = 100;
            for (int i=1;i<samples.Length;++i)
            {
                var a=samples[i-1]; var b=samples[i];
                if (a.s>end) { Submit(); end=a.s+100; }
                var section=route.Data.sections[a.sectionIndex];
                if (section.laneWidth<=0 || section.lanes<1 || b.sectionIndex!=a.sectionIndex) continue;
                var middle = (MapPosition(a) + MapPosition(b)) * .5f;
                if (!visited.Add(new Vector2Int(Mathf.RoundToInt(middle.x*2),Mathf.RoundToInt(middle.z*2)))) continue;
                float width=(float)DriveRoute.RoadHalfWidth(section);
                int j=points.Count;
                Pair(a,width,(float)section.laneWidth);
                Pair(b,width,(float)section.laneWidth);
                indices.Add(j); indices.Add(j+2); indices.Add(j+3);
                indices.Add(j); indices.Add(j+3); indices.Add(j+1);
            }
            Submit();
        }
    }
}
