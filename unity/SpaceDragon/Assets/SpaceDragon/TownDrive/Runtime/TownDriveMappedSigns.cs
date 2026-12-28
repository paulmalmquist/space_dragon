using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Sign = SpaceDragon.TownDrive.DriveSignage;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        Font streetFont;
        Material streetInk;

        void HideOriginalSigns(Transform world)
        {
            var blades = new List<Transform>();
            foreach (var node in world.GetComponentsInChildren<Transform>(true))
            {
                string id = node.name;
                bool blade = id.StartsWith("drive.home.street.", StringComparison.Ordinal);
                if (blade) blades.Add(node);
                if (blade || id.Contains(".street-sign.") || id == "drive.home.stop-face" ||
                    id == "drive.home.stop" || id == "drive.home.stop-back")
                    node.gameObject.SetActive(false);
            }
            // The Babylon exporter baked a metal backing and post into the
            // same draw as other metal trim. Remove only those local triangles.
            foreach (var filter in world.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (!filter.name.StartsWith("drive.home.authored.", StringComparison.Ordinal) ||
                    !filter.name.Contains("metal") || !mesh || !mesh.isReadable || mesh.subMeshCount != 1) continue;
                var vertices = mesh.vertices;
                var indices = mesh.triangles;
                var kept = new List<int>();
                for (int i = 0; i < indices.Length; i += 3)
                {
                    var center = (vertices[indices[i]] + vertices[indices[i+1]] + vertices[indices[i+2]]) / 3;
                    var at = filter.transform.TransformPoint(center);
                    bool backing = false;
                    foreach (var blade in blades)
                    {
                        var relative = Quaternion.Inverse(blade.rotation) * (at - blade.position);
                        if (Math.Abs(relative.z) > .21f) continue;
                        if ((Math.Abs(relative.y) < .26f && Math.Abs(relative.x) < 1.35f) ||
                            (Math.Abs(relative.x) < .08f && at.y < 3.5f)) { backing = true; break; }
                    }
                    if (!backing) { kept.Add(indices[i]); kept.Add(indices[i+1]); kept.Add(indices[i+2]); }
                }
                if (kept.Count == indices.Length) continue;
                var trimmed = Instantiate(mesh);
                trimmed.SetTriangles(kept, 0);
                filter.sharedMesh = trimmed;
                mapAssets.Add(trimmed);
            }
        }

        void BuildMappedSigns(DriveRoute route)
        {
            var signals = Array.ConvertAll(session.Traffic.Signals, s => s.s);
            var plans = Sign.Plan(route.Data, signals, mappedStops: route.Data.mappedStopTurns);
            streetFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            streetInk = new Material(Resources.Load<Shader>("TownDriveSignLettering"));
            streetInk.mainTexture = streetFont.material.mainTexture;
            mapAssets.Add(streetInk);
            var white = MapFinish("FCFAF4"); var red = MapFinish("C01224");
            var black = MapFinish("17191D"); var green = MapFinish("006345");
            var steel = MapFinish("888E8F");
            foreach (var sign in plans)
            {
                float width = (float)sign.width, height = (float)sign.height;
                float across = (float)sign.lateral, y = (float)sign.bottom + height / 2 + RoadSurface;
                var p = route.PointAtDistance(sign.s);
                bool overhead = sign.kind == Sign.Kind.OverheadStreetName;
                if (overhead)
                {
                    // Align with the actual arm, not the corner's tangent.
                    foreach (var signal in signals)
                    {
                        if (Math.Abs(signal - sign.s) > 40) continue;
                        double setback = route.Data.mappedSignalS == null ? 0 : 12;
                        p = route.PointAtDistance(signal - setback);
                        p.x += Math.Sin(p.yaw) * setback; p.z += Math.Cos(p.yaw) * setback;
                        break;
                    }
                }
                if (sign.kind == Sign.Kind.StopBar)
                {
                    float center = route.Data.sections[p.sectionIndex].oneWay ? 0 : width * .5f;
                    var bar = MapAnchor("drive.sign.stop-bar", p, center, RoadSurface + .015f);
                    MapShape(PrimitiveType.Cube, bar, sign.code, Vector3.zero, new Vector3(width,.009f,height),white);
                    continue;
                }
                var post = MapAnchor("drive.sign." + sign.code, p, across, y);
                void Board(float w, float h, float depth, Material color)
                    => MapShape(PrimitiveType.Cube, post, "panel", new Vector3(0,0,depth),new Vector3(w,h,.018f),color);
                if (sign.kind == Sign.Kind.Stop || sign.kind == Sign.Kind.SpeedLimit)
                {
                    float poleHeight = y + height / 2 + (sign.kind == Sign.Kind.Stop ? .18f : -.025f);
                    MapShape(PrimitiveType.Cylinder,post,"post",new Vector3(0,poleHeight/2-y,.056f),
                        new Vector3(.067f,poleHeight/2,.067f),steel);
                }
                if (sign.kind == Sign.Kind.Stop)
                {
                    Octagon(post,width,.012f,red);
                    Octagon(post,width-.032f,.009f,white);
                    Octagon(post,width-.071f,.006f,red);
                    SignText(post,sign.text,width*.78f,height*.32f,0,Color.white);
                }
                else if (sign.kind == Sign.Kind.SpeedLimit)
                {
                    Board(width,height,0,white);
                    Board(width-.033f,height-.033f,-.004f,black);
                    Board(width-.063f,height-.063f,-.008f,white);
                    SignText(post,"SPEED",width*.76f,height*.16f,.31f*height,Color.black);
                    SignText(post,"LIMIT",width*.68f,height*.16f,.115f*height,Color.black);
                    SignText(post,sign.text.Substring(sign.text.LastIndexOf(' ')+1),width*.78f,height*.39f,-.205f*height,Color.black);
                }
                else
                {
                    if (overhead)
                    {
                        float rise = 7 + RoadSurface - y;
                        foreach (float side in new[] { -.38f, .38f })
                            MapShape(PrimitiveType.Cube,post,"bracket",new Vector3(width*side,rise/2,.03f),
                                new Vector3(.046f,rise,.046f),steel);
                    }
                    Board(width,height,0,white);
                    Board(width-.018f,height-.018f,-.004f,green);
                    SignText(post,sign.text,width-.07f,height*.69f,0,Color.white);
                }
            }
            Debug.Log($"[TownDrive] {plans.Count} planned signs and markings on {route.Data.id}");
        }

        void SignText(Transform anchor, string label, float width, float height, float y, Color ink)
        {
            var text = new GameObject("lettering").AddComponent<TextMesh>();
            text.transform.SetParent(anchor,false);
            text.font = streetFont;
            text.fontSize = 110;
            text.fontStyle = FontStyle.Bold;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = ink;
            text.text = label;
            var renderer = text.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = streetInk;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var bounds = renderer.localBounds;
            float sy = height / Mathf.Max(.001f,bounds.size.y);
            var scale = new Vector3(Mathf.Min(sy,width / Mathf.Max(.001f,bounds.size.x)),sy,1);
            text.transform.localScale = scale;
            text.transform.localPosition = new Vector3(0,y,-.023f) - Vector3.Scale(bounds.center,scale);
            streetInk.mainTexture = streetFont.material.mainTexture;
        }

        void Octagon(Transform parent, float width, float z, Material paint)
        {
            var node = new GameObject("R1-1");
            node.transform.SetParent(parent,false);
            var mesh = new Mesh { name = "R1-1" };
            var vertices = new Vector3[9];
            var indices = new int[24];
            float radius = width * .5f / Mathf.Cos(Mathf.PI/8);
            vertices[8] = new Vector3(0,0,z);
            for (int i = 0; i < 8; ++i)
            {
                float angle = (i + .5f) * Mathf.PI / 4;
                vertices[i] = new Vector3(radius*Mathf.Cos(angle),radius*Mathf.Sin(angle),z);
                indices[i*3] = 8; indices[i*3+1] = (i+1)%8; indices[i*3+2] = i;
            }
            mesh.vertices = vertices; mesh.triangles = indices; mesh.RecalculateNormals();
            mapAssets.Add(mesh);
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            node.AddComponent<MeshRenderer>().sharedMaterial = paint;
        }
    }
}
