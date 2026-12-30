using System.Collections.Generic;
using SpaceDragon.Family;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    internal sealed partial class ContactHome
    {
        private static readonly Vector3 PlanOrigin = new Vector3(-115, 0, -80);
        private const float Foot = .3048f;
        private const float MarkerRadius = .36f;
        private GameObject planSet, planWalker, planStar;
        private ContactWalker planActor;
        private readonly GameObject[] planLevels = new GameObject[2];
        private Vector3 planCenter, planVelocity;
        private float planSizeVelocity, markerTurn;

        // Build the detached cutaway only on demand. Each level is one mesh with
        // a point-sampled swatch strip, even when many props share the same paint.
        private sealed class Template
        {
            public readonly Vector3[] Positions, Normals;
            public readonly int[] Indices;
            public Template(PrimitiveType type)
            {
                var shape = GameObject.CreatePrimitive(type);
                shape.SetActive(false);
                var source = shape.GetComponent<MeshFilter>().sharedMesh;
                Positions = source.vertices;
                Normals = source.normals;
                Indices = source.triangles;
                Object.Destroy(shape);
            }
        }

        private GameObject BuildLevel(ContactPlan.Floor floor, string title, Template box, Template ball, Template cylinder)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var indices = new List<int>();
            var uv = new List<Vector2>();
            var strip = new Texture2D(floor.parts.Length, 1, TextureFormat.RGBA32, false)
                { name = title + " paints", filterMode = FilterMode.Point };
            owned.Add(strip);
            for (int i = 0; i < floor.parts.Length; i++)
            {
                var part = floor.parts[i];
                var primitive = part.kind == "ball" ? ball : part.kind == "cylinder" ? cylinder : box;
                var scale = new Vector3(part.w, part.kind == "cylinder" ? part.h / 2 : part.h, part.l);
                var inverse = new Vector3(1 / scale.x, 1 / scale.y, 1 / scale.z);
                var rotation = Quaternion.Euler(0, part.yaw, 0);
                var center = new Vector3(part.x, part.y, -part.d);
                ColorUtility.TryParseHtmlString(part.color, out var color);
                strip.SetPixel(i, 0, color);
                var swatch = new Vector2((i + .5f) / strip.width, .5f);
                int offset = vertices.Count;
                foreach (var index in primitive.Indices) indices.Add(index + offset);
                for (int j = 0; j < primitive.Positions.Length; j++)
                {
                    vertices.Add((center + rotation * Vector3.Scale(primitive.Positions[j], scale)) * Foot);
                    normals.Add(rotation * Vector3.Scale(primitive.Normals[j], inverse).normalized);
                    uv.Add(swatch);
                }
            }
            strip.Apply(false, true);
            var finish = new Material(palette) { name = title + " palette" };
            owned.Add(finish);
            finish.SetTexture("_BaseMap", strip);
            var mesh = new Mesh { name = title };
            owned.Add(mesh);
            if (vertices.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            var result = new GameObject(title);
            result.transform.SetParent(planSet.transform, false);
            result.AddComponent<MeshFilter>().sharedMesh = mesh;
            result.AddComponent<MeshRenderer>().sharedMaterial = finish;
            return result;
        }

        public void OpenPlan(ContactPlan source, bool fromBedroom = false)
        {
            if (planSet != null) { planSet.SetActive(true); return; }
            planSet = new GameObject("Two level walk");
            planSet.transform.SetParent(transform, false);
            planSet.transform.position = PlanOrigin;
            var box = new Template(PrimitiveType.Cube);
            var ball = new Template(PrimitiveType.Sphere);
            var cylinder = new Template(PrimitiveType.Cylinder);
            planLevels[0] = BuildLevel(source.floors[0], "Ground floor", box, ball, cylinder);
            planLevels[1] = BuildLevel(source.floors[1], "Upper floor", box, ball, cylinder);
            var walker = new Batch();
            walker.Round(Paint.Ink, Vector3.up * .025f, MarkerRadius, MarkerRadius, .04f);
            walker.Round(Paint.Sky, Vector3.up * .052f, .31f, .31f, .02f);
            walker.Box(Paint.Gold, 0, .052f, .32f, .12f, .024f, .14f);
            planWalker = walker.Finish(this, "Walk marker");
            planWalker.transform.SetParent(planSet.transform, false);
            planActor = ContactWalker.TryCreate(fromBedroom ? FamilyMember.Lyla : FamilyMember.Luke, planSet.transform);
            var star = new Batch();
            star.Box(Paint.Gold, 0, 0, 0, .48f, .48f, .48f, 45);
            star.Box(Paint.Ivory, 0, 0, 0, .5f, .24f, .24f);
            planStar = star.Finish(this, "Porch marker");
            planStar.transform.SetParent(planSet.transform, false);
            planStar.transform.localPosition = new Vector3(source.goal.x * Foot, .57f, -source.goal.d * Foot);
            var lamp = new GameObject("Plan fill");
            lamp.transform.SetParent(planSet.transform, false);
            lamp.transform.localPosition = new Vector3(14, 23, -27) * Foot;
            var fill = lamp.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = 23;
            fill.intensity = 31;
            fill.color = new Color(1, .91f, .79f);
            fill.shadows = LightShadows.None;
        }

        public void ClosePlan()
        {
            planActor?.Show(false);
            if (planSet != null) planSet.SetActive(false);
        }

        public void FramePlan(ContactPlanWalk walk, float yaw, float pitch, float facing, bool wide,
            float seconds = 0, float strideSeconds = 0)
        {
            // The camera may be unsmoothed or filmed at a fixed step. The
            // character still follows the actual distance walked on the plan.
            float dt = strideSeconds > 0 ? strideSeconds : seconds;
            bool upper = walk.Level == 1;
            if (planLevels[1].activeSelf != upper || planLevels[0].activeSelf == upper)
            {
                dt = seconds = 0; // Floor change is a cut.
                planLevels[0].SetActive(!upper);
                planLevels[1].SetActive(upper);
                planStar.SetActive(!upper);
            }
            var point = new Vector3(walk.Feet.x, 0, -walk.Feet.d) * Foot;
            var step = point - planWalker.transform.localPosition;
            if (step.x * step.x + step.z * step.z > 1) dt = seconds = 0; // Room shortcut.
            planWalker.transform.localPosition = point + Vector3.up * (Foot * walk.Current.MarkerHeight(walk.Feet, MarkerRadius / Foot));
            if (dt > 0)
                facing = Mathf.SmoothDampAngle(planWalker.transform.localEulerAngles.y, facing, ref markerTurn, .085f, Mathf.Infinity, dt);
            planWalker.transform.localRotation = Quaternion.Euler(0, facing, 0);
            planActor?.Present(planWalker.transform.position + Vector3.up * .062f, planWalker.transform.rotation, dt);
            var center = wide ? new Vector3(upper ? 14 : 19, 1, upper ? -25.5f : -30) * Foot : point;
            // A rotated rectangle must fit in both axes, including on portrait screens.
            var orbit = Quaternion.Euler(pitch, yaw, 0);
            float angle = yaw * Mathf.Deg2Rad;
            float c = Mathf.Abs(Mathf.Cos(angle)), s = Mathf.Abs(Mathf.Sin(angle));
            float w = upper ? 14 : 19, d = upper ? 25.5f : 30;
            var layout = new ContactWalkLayout(Screen.height);
            float size = wide
                ? layout.OverviewSize(w * c + d * s, (w * s + d * c) * Mathf.Sin(pitch * Mathf.Deg2Rad), viewer.aspect) * Foot
                : Mathf.Max(3.3f, 2.6f / viewer.aspect);
            if (seconds > 0)
            {
                center = Vector3.SmoothDamp(planCenter, center, ref planVelocity, .10f, Mathf.Infinity, seconds);
                size = Mathf.SmoothDamp(viewer.orthographicSize, size, ref planSizeVelocity, .10f, Mathf.Infinity, seconds);
            }
            else
            {
                planVelocity = Vector3.zero;
                planSizeVelocity = markerTurn = 0;
            }
            planCenter = center;
            viewer.orthographicSize = size;
            // Shift along screen up so turning never slides the marker behind the panel.
            var offset = orbit * new Vector3(0, -layout.CameraDrop(size), -26);
            viewer.transform.SetPositionAndRotation(PlanOrigin + center + offset, orbit);
        }
    }
}
