using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Editor
{
    public static partial class TownDriveProject
    {
        public const string SliceFenceReceipt = "Builds/town-drive-slice-fences-receipt.json";
        public const string SliceFenceMeshFolder = SliceArtFolder + "/FenceMeshes";
        public const string SliceFenceArchive = "TownDrive.SliceFenceRollback";

        [Serializable] public sealed class SliceFenceComponent
        {
            public string kind;
            public int subMesh;
            // Offsets into the ORIGINAL submesh's index array, not triangle IDs.
            public int[] triangleOffsets;
            public Bounds worldBounds;
            public float centerS, distance;
            public Vector3 axisStart, axisEnd;
            public bool allVerticesInside;
            public string fenceGroup;
        }
        [Serializable] public sealed class SliceFenceMeshChange
        {
            public string rendererPath, archivePath, sourceAsset, sourceGuid, sourceMeshName;
            public long sourceFileId, derivativeFileId;
            public string derivativeAsset, derivativeGuid;
            public int sourceVertices, sourceTriangles, derivedTriangles;
            public float[] worldMatrix;
            public string vertexDataSha256, beforeGeometrySha256, afterGeometrySha256;
            public string outsideBeforeSha256, outsideAfterSha256;
            public SliceFenceComponent[] removed;
        }
        [Serializable] public sealed class SliceFenceEvidence
        {
            public string result = "Succeeded", sourceAssetId = "home-neighborhood", scope;
            public string routeSha256, sourceManifestSha256;
            public int stage, changedRenderers, removedRailBoxes, removedPosts, removedTriangles, completeFences;
            public SliceFenceMeshChange[] meshes;
        }
        sealed class FenceCandidate
        {
            public MeshRenderer renderer;
            public Transform lotGroup;
            public SliceFenceComponent component;
        }

        /// <summary>
        /// The mapped-lot exports batch entire houses by material. Remove only
        /// recognized fence boxes, never a renderer/cell or an out-of-slice face.
        /// The live renderer identity and its LOD references remain unchanged.
        /// </summary>
        public static void ApplySliceFences(GameObject world)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (SliceStage < 3) return;
            var existingArchive = world.transform.Find(SliceFenceArchive);
            if (existingArchive != null)
            {
                // A repeated call must not archive the derivative or remove twice.
                var previous = JsonUtility.FromJson<SliceFenceEvidence>(File.ReadAllText(SliceFenceReceipt));
                foreach (var item in previous.meshes)
                {
                    var live = world.transform.Find(item.rendererPath)?.GetComponent<MeshFilter>();
                    var original = world.transform.Find(item.archivePath)?.GetComponent<MeshFilter>();
                    if (live == null || original == null ||
                        SliceFenceGeometryFingerprint(live.sharedMesh) != item.afterGeometrySha256 ||
                        SliceFenceGeometryFingerprint(original.sharedMesh) != item.beforeGeometrySha256)
                        throw new InvalidDataException("Slice fence rollback no longer matches: " + item.rendererPath);
                }
                return;
            }
            var data = JsonUtility.FromJson<SliceRouteEnvelope>(File.ReadAllText(DataPath));
            var route = new DriveRoute(data.route); var spans = LoadSliceSpans();
            var report = new SliceFenceEvidence {
                stage = SliceStage, routeSha256 = HashFile(DataPath), sourceManifestSha256 = HashFile(ManifestPath),
                scope = "SD-088: complete mapped-lot fence groups only: two matching white .10x.12 rails at Y.43/.94 and collinear curb .14x1.24x.14 posts at Y.62. All group vertices must lie within documented 45m lateral span envelope and S175 terminal cap. Incomplete/boundary-crossing rail pairs keep their posts. Source meshes archived once, inactive/EditorOnly; index-only live derivatives retain vertex channels, transforms, materials, renderer/LOD identity and all out-of-slice triangles."
            };
            Folder(SliceArtFolder); Folder(SliceFenceMeshFolder);
            var changes = new List<SliceFenceMeshChange>();
            GameObject archiveRoot = null;
            var candidates = new List<FenceCandidate>();
            foreach (var renderer in world.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!IsSliceFenceLotRenderer(renderer, world.transform)) continue;
                var filter = renderer.GetComponent<MeshFilter>();
                var source = filter != null ? filter.sharedMesh : null;
                if (source == null) continue;
                var lot = renderer.transform;
                while (!lot.name.StartsWith("drive.home.mapped-lots.", StringComparison.Ordinal)) lot = lot.parent;
                var components = FindSliceFenceComponents(source, renderer.transform.localToWorldMatrix,
                    renderer.sharedMaterials.Select(material => material == null ? "" : material.name).ToArray(),
                    point => SliceOverridesPlant(route, point, spans), true);
                candidates.AddRange(components.Select(component => new FenceCandidate { renderer = renderer, lotGroup = lot, component = component }));
            }
            var approved = new HashSet<SliceFenceComponent>();
            foreach (var cell in candidates.GroupBy(item => item.lotGroup))
            {
                var selected = SelectCompleteSliceFenceComponents(cell.Select(item => item.component).ToArray());
                string cellPath = SliceFenceRelativePath(cell.Key, world.transform);
                foreach (var component in selected)
                {
                    component.fenceGroup = HashText(cellPath + ":" + component.fenceGroup).Substring(0, 20);
                    approved.Add(component);
                }
            }
            foreach (var batch in candidates.Where(item => approved.Contains(item.component)).GroupBy(item => item.renderer))
            {
                var renderer = batch.Key; var filter = renderer.GetComponent<MeshFilter>(); var source = filter.sharedMesh;
                var matrix = renderer.transform.localToWorldMatrix; var removed = batch.Select(item => item.component).ToArray();
                if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string sourceGuid, out long sourceFileId))
                    throw new InvalidDataException("Fence source mesh is not recoverable: " + renderer.name);
                if (renderer.GetComponent<Collider>() != null || source.blendShapeCount != 0)
                    throw new InvalidDataException("Fence source ceased being static presentation-only geometry: " + renderer.name);
                string relativePath = SliceFenceRelativePath(renderer.transform, world.transform);
                string identity = HashText(relativePath).Substring(0, 20);
                string path = SliceFenceMeshFolder + "/" + identity + ".asset";
                var derivative = BuildSliceFenceDerivative(source, removed);
                string outsideBefore = SliceFenceOutsideFingerprint(source, matrix, route, spans);
                string outsideAfter = SliceFenceOutsideFingerprint(derivative, matrix, route, spans);
                if (SliceFenceVertexFingerprint(source) != SliceFenceVertexFingerprint(derivative) || outsideBefore != outsideAfter)
                    throw new InvalidDataException("Fence removal changed retained geometry: " + relativePath);
                var persisted = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (persisted == null) { persisted = derivative; AssetDatabase.CreateAsset(persisted, path); }
                else { EditorUtility.CopySerialized(derivative, persisted); Object.DestroyImmediate(derivative); EditorUtility.SetDirty(persisted); }
                if (archiveRoot == null)
                {
                    archiveRoot = new GameObject(SliceFenceArchive);
                    archiveRoot.transform.SetParent(world.transform, false);
                    archiveRoot.tag = "EditorOnly"; archiveRoot.SetActive(false);
                }
                var archive = new GameObject(identity); archive.transform.SetParent(archiveRoot.transform, false);
                archive.transform.position = renderer.transform.position;
                archive.transform.rotation = renderer.transform.rotation;
                var worldScale = world.transform.lossyScale;
                var sourceScale = renderer.transform.lossyScale;
                archive.transform.localScale = new Vector3(sourceScale.x / worldScale.x, sourceScale.y / worldScale.y, sourceScale.z / worldScale.z);
                archive.tag = "EditorOnly"; archive.SetActive(false);
                archive.AddComponent<MeshFilter>().sharedMesh = source;
                EditorUtility.CopySerialized(renderer, archive.AddComponent<MeshRenderer>());
                filter.sharedMesh = persisted;
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(persisted, out string derivativeGuid, out long derivativeFileId);
                foreach (var component in removed)
                {
                    var near = SliceNearest(route, component.worldBounds.center);
                    component.centerS = near.x; component.distance = near.y;
                    if (component.kind == "rail") report.removedRailBoxes++; else report.removedPosts++;
                    report.removedTriangles += component.triangleOffsets.Length;
                }
                changes.Add(new SliceFenceMeshChange {
                    rendererPath = relativePath, archivePath = SliceFenceArchive + "/" + identity,
                    sourceAsset = AssetDatabase.GetAssetPath(source), sourceGuid = sourceGuid, sourceFileId = sourceFileId, sourceMeshName = source.name,
                    derivativeAsset = path, derivativeGuid = derivativeGuid, derivativeFileId = derivativeFileId,
                    sourceVertices = source.vertexCount, sourceTriangles = SliceFenceTriangleCount(source), derivedTriangles = SliceFenceTriangleCount(persisted),
                    worldMatrix = Enumerable.Range(0, 16).Select(index => matrix[index]).ToArray(),
                    vertexDataSha256 = SliceFenceVertexFingerprint(source),
                    beforeGeometrySha256 = SliceFenceGeometryFingerprint(source), afterGeometrySha256 = SliceFenceGeometryFingerprint(persisted),
                    outsideBeforeSha256 = outsideBefore, outsideAfterSha256 = outsideAfter, removed = removed
                });
            }
            report.meshes = changes.ToArray(); report.changedRenderers = changes.Count; report.completeFences = report.removedRailBoxes / 2;
            Directory.CreateDirectory("Builds"); File.WriteAllText(SliceFenceReceipt, JsonUtility.ToJson(report, true));
            Debug.Log("TOWN_DRIVE_SLICE_FENCES " + report.removedRailBoxes + " rail boxes / " + report.removedPosts + " posts removed from " + report.changedRenderers + " mapped-lot renderers; source rollback retained.");
        }

        static bool IsSliceFenceLotRenderer(MeshRenderer renderer, Transform world)
        {
            bool mapped = false, home = false;
            for (var at = renderer.transform; at != null && at != world; at = at.parent)
            {
                if (at.CompareTag("EditorOnly")) return false;
                mapped |= at.name.StartsWith("drive.home.mapped-lots.", StringComparison.Ordinal);
                home |= at.name == "TownDrive.Asset.home-neighborhood";
            }
            return mapped && home && renderer.name.StartsWith("drive.development.", StringComparison.Ordinal);
        }

        static string SliceFenceRelativePath(Transform at, Transform root)
        {
            var parts = new List<string>();
            for (; at != root; at = at.parent)
            {
                if (at == null) throw new InvalidDataException("Fence renderer left the supplied world.");
                parts.Add(at.name);
            }
            parts.Reverse(); return string.Join("/", parts);
        }

        // Imported box faces have duplicated vertices for hard normals/UV seams.
        // Connectivity must weld coincident positions, not just shared indices.
        // This weld is for classification only; output keeps every original vertex.
        public static SliceFenceComponent[] FindSliceFenceComponents(Mesh mesh, Matrix4x4 matrix,
            string[] materialNames, Func<Vector3, bool> inScope, bool includeOutOfScope = false)
        {
            if (mesh == null || materialNames.Length != mesh.subMeshCount) throw new ArgumentException("Fence material/submesh mismatch.");
            var positions = mesh.vertices.Select(point => matrix.MultiplyPoint3x4(point)).ToArray();
            var found = new List<SliceFenceComponent>();
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                string material = materialNames[sub];
                bool white = material.StartsWith("drive.pbr.paint-white", StringComparison.Ordinal);
                bool curb = material.StartsWith("drive.pbr.curb", StringComparison.Ordinal);
                if (!white && !curb) continue;
                if (mesh.GetTopology(sub) != MeshTopology.Triangles) throw new InvalidDataException("Fence mesh requires triangle topology.");
                var indices = mesh.GetTriangles(sub);
                var parent = Enumerable.Range(0, positions.Length).ToArray();
                int Root(int index) { while (parent[index] != index) { parent[index] = parent[parent[index]]; index = parent[index]; } return index; }
                void Join(int a, int b) { parent[Root(b)] = Root(a); }
                var welded = new Dictionary<Vector3Int, int>();
                foreach (int index in indices.Distinct())
                {
                    var key = FenceWeldKey(positions[index]);
                    if (welded.TryGetValue(key, out int other)) Join(index, other); else welded.Add(key, index);
                }
                for (int offset = 0; offset < indices.Length; offset += 3) { Join(indices[offset], indices[offset + 1]); Join(indices[offset], indices[offset + 2]); }
                var components = new Dictionary<int, List<int>>();
                for (int offset = 0; offset < indices.Length; offset += 3)
                {
                    int key = Root(indices[offset]);
                    if (!components.TryGetValue(key, out var triangles)) components.Add(key, triangles = new List<int>());
                    triangles.Add(offset);
                }
                foreach (var offsets in components.Values.OrderBy(value => value[0]))
                {
                    if (offsets.Count != 12) continue; // Exact six-face source box, never house/wall islands.
                    var vertices = offsets.SelectMany(offset => new[] { indices[offset], indices[offset + 1], indices[offset + 2] }).Distinct().ToArray();
                    var corners = vertices.Select(index => positions[index]).GroupBy(FenceWeldKey).Select(group => group.First()).ToArray();
                    if (corners.Length != 8) continue;
                    var bounds = new Bounds(corners[0], Vector3.zero); foreach (var point in corners.Skip(1)) bounds.Encapsulate(point);
                    string kind = FenceBoxKind(corners, bounds, white, curb);
                    if (kind == null) continue;
                    bool inside = vertices.All(index => inScope(positions[index]));
                    if (!inside && !includeOutOfScope) continue;
                    var axis = FenceBoxAxis(corners, bounds);
                    found.Add(new SliceFenceComponent { kind = kind, subMesh = sub, triangleOffsets = offsets.ToArray(),
                        worldBounds = bounds, allVerticesInside = inside, axisStart = axis[0], axisEnd = axis[1] });
                }
            }
            return found.ToArray();
        }

        static Vector3[] FenceBoxAxis(Vector3[] corners, Bounds bounds)
        {
            var bottom = corners.Where(point => Mathf.Abs(point.y - bounds.min.y) < .002f).ToArray();
            var edges = new List<(float length, Vector3 midpoint)>();
            for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++)
                edges.Add((Vector3.Distance(bottom[a], bottom[b]), (bottom[a] + bottom[b]) * .5f));
            var ends = edges.OrderBy(edge => edge.length).Take(2).Select(edge => new Vector3(edge.midpoint.x, 0, edge.midpoint.z)).ToArray();
            return ends;
        }

        /// <summary>
        /// Pass one mapped-lot cell's components, including out-of-scope boxes.
        /// Its two rails occupy equal horizontal endpoints; posts share that
        /// centerline. Keep the entire group if any member reaches past scope.
        /// </summary>
        public static SliceFenceComponent[] SelectCompleteSliceFenceComponents(SliceFenceComponent[] candidates)
        {
            var selected = new HashSet<SliceFenceComponent>();
            foreach (var low in candidates.Where(item => item.kind == "rail" && item.worldBounds.center.y < .7f))
            {
                bool SameLine(SliceFenceComponent other) =>
                    (Vector3.Distance(low.axisStart, other.axisStart) < .004f && Vector3.Distance(low.axisEnd, other.axisEnd) < .004f) ||
                    (Vector3.Distance(low.axisStart, other.axisEnd) < .004f && Vector3.Distance(low.axisEnd, other.axisStart) < .004f);
                var uppers = candidates.Where(item => item.kind == "rail" && item.worldBounds.center.y > .7f && SameLine(item)).ToArray();
                if (uppers.Length != 1) continue;
                var delta = low.axisEnd - low.axisStart; float length = delta.magnitude; var direction = delta / length;
                var posts = candidates.Where(item => item.kind == "post").Where(item =>
                {
                    var point = new Vector3(item.worldBounds.center.x, 0, item.worldBounds.center.z);
                    float along = Vector3.Dot(point - low.axisStart, direction);
                    return along >= -.10f && along <= length + .10f && Vector3.Distance(point, low.axisStart + direction * along) < .12f;
                }).ToArray();
                if (posts.Length < 2 || !low.allVerticesInside || !uppers[0].allVerticesInside || posts.Any(item => !item.allVerticesInside)) continue;
                string group = "pair-" + Array.IndexOf(candidates, low);
                foreach (var item in posts.Concat(new[] { low, uppers[0] })) { item.fenceGroup = group; selected.Add(item); }
            }
            // Original component order keeps receipt and derivative deterministic.
            return candidates.Where(selected.Contains).ToArray();
        }

        static Vector3Int FenceWeldKey(Vector3 point) => new Vector3Int(Mathf.RoundToInt(point.x * 10000), Mathf.RoundToInt(point.y * 10000), Mathf.RoundToInt(point.z * 10000));

        static string FenceBoxKind(Vector3[] corners, Bounds bounds, bool white, bool curb)
        {
            const float tolerance = .012f;
            if (corners.Any(point => Mathf.Abs(point.y - bounds.min.y) > .002f && Mathf.Abs(point.y - bounds.max.y) > .002f)) return null;
            var bottom = corners.Where(point => Mathf.Abs(point.y - bounds.min.y) < .002f).ToArray();
            if (bottom.Length != 4) return null;
            var lengths = new List<float>();
            for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++) lengths.Add(Vector3.Distance(bottom[a], bottom[b]));
            lengths.Sort(); float across = lengths[0], along = lengths[2];
            // Two paired edges and equal diagonals distinguish rotated rectangular
            // boxes from other eight-corner geometry with a similar world AABB.
            if (Mathf.Abs(lengths[0] - lengths[1]) > .003f || Mathf.Abs(lengths[2] - lengths[3]) > .003f ||
                Mathf.Abs(lengths[4] - lengths[5]) > .003f || Mathf.Abs(lengths[5] * lengths[5] - across * across - along * along) > .025f) return null;
            if (white && Mathf.Abs(bounds.size.y - .12f) <= tolerance && Mathf.Abs(across - .10f) <= tolerance && along >= 2 && along <= 40 &&
                (Mathf.Abs(bounds.center.y - .43f) <= tolerance || Mathf.Abs(bounds.center.y - .94f) <= tolerance)) return "rail";
            if (curb && Mathf.Abs(bounds.size.y - 1.24f) <= tolerance && Mathf.Abs(bounds.center.y - .62f) <= tolerance &&
                Mathf.Abs(across - .14f) <= tolerance && Mathf.Abs(along - .14f) <= tolerance) return "post";
            return null;
        }

        public static Mesh BuildSliceFenceDerivative(Mesh source, SliceFenceComponent[] removed)
        {
            var result = Object.Instantiate(source); result.name = source.name + ".slice-fences";
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                var indices = source.GetTriangles(sub);
                var omit = new HashSet<int>(removed.Where(item => item.subMesh == sub).SelectMany(item => item.triangleOffsets));
                if (omit.Any(offset => offset < 0 || offset % 3 != 0 || offset + 2 >= indices.Length)) throw new ArgumentException("Invalid source triangle offset.");
                var retained = new List<int>(indices.Length);
                for (int offset = 0; offset < indices.Length; offset += 3)
                    if (!omit.Contains(offset)) { retained.Add(indices[offset]); retained.Add(indices[offset + 1]); retained.Add(indices[offset + 2]); }
                result.SetTriangles(retained, sub, false);
            }
            // Unused removed vertices deliberately remain: channel identity and
            // original bounds keep UVs, lighting and LOD/culling behavior stable.
            result.bounds = source.bounds;
            return result;
        }

        public static int SliceFenceTriangleCount(Mesh mesh) => Enumerable.Range(0, mesh.subMeshCount).Sum(sub => (int)mesh.GetIndexCount(sub) / 3);

        public static string SliceFenceVertexFingerprint(Mesh mesh) => FenceHash(writer =>
        {
            writer.Write(mesh.vertexCount);
            foreach (var point in mesh.vertices) { writer.Write(point.x); writer.Write(point.y); writer.Write(point.z); }
            writer.Write(mesh.normals.Length); foreach (var normal in mesh.normals) { writer.Write(normal.x); writer.Write(normal.y); writer.Write(normal.z); }
            writer.Write(mesh.tangents.Length); foreach (var tangent in mesh.tangents) { writer.Write(tangent.x); writer.Write(tangent.y); writer.Write(tangent.z); writer.Write(tangent.w); }
            writer.Write(mesh.colors.Length); foreach (var color in mesh.colors) { writer.Write(color.r); writer.Write(color.g); writer.Write(color.b); writer.Write(color.a); }
            for (int channel = 0; channel < 8; channel++)
            {
                var uv = new List<Vector4>(); mesh.GetUVs(channel, uv); writer.Write(uv.Count);
                foreach (var value in uv) { writer.Write(value.x); writer.Write(value.y); writer.Write(value.z); writer.Write(value.w); }
            }
            writer.Write(mesh.boneWeights.Length);
            foreach (var bone in mesh.boneWeights)
            {
                writer.Write(bone.boneIndex0); writer.Write(bone.boneIndex1); writer.Write(bone.boneIndex2); writer.Write(bone.boneIndex3);
                writer.Write(bone.weight0); writer.Write(bone.weight1); writer.Write(bone.weight2); writer.Write(bone.weight3);
            }
            writer.Write(mesh.bindposes.Length); foreach (var pose in mesh.bindposes) for (int index = 0; index < 16; index++) writer.Write(pose[index]);
            var bounds = mesh.bounds;
            writer.Write(bounds.center.x); writer.Write(bounds.center.y); writer.Write(bounds.center.z);
            writer.Write(bounds.extents.x); writer.Write(bounds.extents.y); writer.Write(bounds.extents.z);
        });

        public static string SliceFenceGeometryFingerprint(Mesh mesh) => FenceHash(writer =>
        {
            writer.Write(SliceFenceVertexFingerprint(mesh)); writer.Write(mesh.subMeshCount);
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                writer.Write((int)mesh.GetTopology(sub)); var indices = mesh.GetIndices(sub); writer.Write(indices.Length);
                foreach (int index in indices) writer.Write(index);
            }
        });

        public static string SliceFenceOutsideFingerprint(Mesh mesh, Matrix4x4 matrix, DriveRoute route, SliceSpan[] spans) => FenceHash(writer =>
        {
            var vertices = mesh.vertices.Select(point => matrix.MultiplyPoint3x4(point)).ToArray();
            var inside = vertices.Select(point => SliceOverridesPlant(route, point, spans)).ToArray();
            writer.Write(mesh.subMeshCount);
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                writer.Write(sub); var indices = mesh.GetTriangles(sub);
                for (int at = 0; at < indices.Length; at += 3)
                {
                    if (inside[indices[at]] && inside[indices[at + 1]] && inside[indices[at + 2]]) continue;
                    for (int corner = 0; corner < 3; corner++)
                    {
                        int index = indices[at + corner]; var point = vertices[index]; writer.Write(index); writer.Write(point.x); writer.Write(point.y); writer.Write(point.z);
                    }
                }
            }
        });

        static string FenceHash(Action<BinaryWriter> emit)
        {
            using (var stream = new MemoryStream())
            {
                using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true)) emit(writer);
                using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(stream.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
