using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// The suit chapter one grows on each of them, fully on, for the boarding run. It reads the same
    /// suit files, armour and weave pictures from StoryData (StreamingAssets/Story in a player) and
    /// uses the same colours as Runtime/Story/StoryCompany.cs, moved by the same skeleton; a Python
    /// test keeps the two colour lists equal. Only the suit is drawn: it covers everything below the
    /// head, and the head stays under an opaque helmet. No body mesh, face or likeness is loaded.
    /// The Dogfight assembly doesn't depend on the story's, so the few lines that read the files
    /// are repeated here.
    /// </summary>
    public sealed partial class BoardingSuitFigure
    {
        /// <summary>Each of them as chapter one dresses them (StoryCompany.Gather): body file, suit file, plate, light, weave.</summary>
        public struct Look
        {
            public string body, suit;
            public Color plate, light, cloth;
        }

        public static readonly Dictionary<string, Look> Looks = new Dictionary<string, Look>(StringComparer.OrdinalIgnoreCase)
        {
            ["paul"] = new Look { body = "paul.sdm", suit = "paul.suit", plate = new Color(.030f, .031f, .036f), light = new Color(1, .045f, .03f), cloth = new Color(.045f, .045f, .052f) },
            ["maria"] = new Look { body = "maria.sdm", suit = "maria.suit", plate = new Color(.52f, .13f, .66f), light = new Color(.80f, .45f, 1), cloth = new Color(.20f, .07f, .27f) },
            ["luke"] = new Look { body = "luke.sdm", suit = "luke.suit", plate = new Color(.045f, .25f, .74f), light = new Color(1, .55f, .10f), cloth = new Color(.075f, .11f, .19f) },
            ["luna"] = new Look { body = "luna.sdm", suit = "luna.suit", plate = new Color(1, .33f, .58f), light = new Color(1, .55f, .78f), cloth = new Color(.46f, .12f, .26f) },
            ["lyla"] = new Look { body = "luna.sdm", suit = "lyla.suit", plate = new Color(.72f, .75f, .80f), light = new Color(.55f, .85f, 1), cloth = new Color(.19f, .21f, .25f) },
        };

        public readonly Transform root;
        public readonly BoardingHelmet Helmet;
        public Material SeamLight => glow;
        public readonly SkinnedMeshRenderer layer;
        /// <summary>Feet to top of the neck, in metres, as built.</summary>
        public readonly float height;
        private readonly Transform[] bone;
        private readonly Quaternion[] rest;
        private readonly Transform pelvis, head, upperL, upperR, foreL, foreR, handL, handR, thighL, thighR, calfL, calfR, footL, footR, spine2;
        private readonly Material under, plate, glow;
        private readonly Color light;
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private float flying, working, time;
        private readonly Quaternion[] deckPose;
        public const float DeckLean = 80f;

#if UNITY_EDITOR
        private static string Folder => Path.Combine(Path.GetDirectoryName(Application.dataPath), "StoryData");
#else
        private static string Folder => Path.Combine(Application.streamingAssetsPath, "Story");
#endif
        private static bool Has(string name)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return false; // The web player keeps the story in Resources for chapter one only.
#else
            return File.Exists(Path.Combine(Folder, name));
#endif
        }
        private static byte[] Bytes(string name) => File.ReadAllBytes(Path.Combine(Folder, name));

        [StructLayout(LayoutKind.Sequential, Pack = 1)] private struct Small4 { public sbyte x, y, z, w; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] private struct Byte4 { public byte x, y, z, w; }

        /// <summary>Reads the little files made by tools/story, front to back, as StoryFiles.Reader does.</summary>
        private sealed class Reader
        {
            private readonly byte[] data;
            private int at;
            public Reader(byte[] bytes, string mark)
            {
                data = bytes;
                if (data.Length < 4 || Encoding.ASCII.GetString(data, 0, 4) != mark) throw new InvalidDataException("Expected " + mark);
                at = 4;
            }
            public T One<T>() where T : struct => Many<T>(1)[0];
            public T[] Many<T>(int count) where T : struct
            {
                int bytes = count * Marshal.SizeOf<T>();
                if (count < 0 || at + bytes > data.Length) throw new InvalidDataException("The suit file ends early");
                var all = MemoryMarshal.Cast<byte, T>(new ReadOnlySpan<byte>(data, at, bytes)).ToArray();
                at += bytes;
                return all;
            }
            public string Text()
            {
                int length = data[at++];
                string text = Encoding.UTF8.GetString(data, at, length);
                at += length;
                return text;
            }
        }

        private Texture2D Picture(string name, bool data)
        {
            var picture = Own(new Texture2D(2, 2, TextureFormat.RGBA32, true, data) { name = name });
            ImageConversion.LoadImage(picture, Bytes(name), false);
            picture.anisoLevel = 8;
            if (picture.width % 4 == 0 && picture.height % 4 == 0) picture.Compress(!data);
            picture.Apply(false, true);
            return picture;
        }

        /// <summary>Every StoryData file the boarding suits read, for a Windows build to carry.</summary>
        public static IEnumerable<string> Files
        {
            get
            {
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "armor_c.jpg", "armor_n.jpg", "armor_m.png", "weave_c.jpg", "weave_n.jpg", "weave_m.png" };
                foreach (var look in Looks.Values) { seen.Add(look.body); seen.Add(look.suit); }
                foreach (var member in Looks.Keys) seen.Add(member + ".helmet");
                return seen;
            }
        }

        /// <summary>True when this player carries the story files for that member's suit.</summary>
        public static bool Available(string member) =>
            member != null && Looks.TryGetValue(member, out var look) && Has(look.body) && Has(look.suit)
            && Has("armor_c.jpg") && Has("armor_n.jpg") && Has("armor_m.png") && Has("weave_c.jpg") && Has("weave_n.jpg") && Has("weave_m.png");

        /// <summary>
        /// Builds the member's suit under <paramref name="parent"/>, its feet at the parent's origin.
        /// <paramref name="lit"/> is any URP Lit material the scene already ships; it is copied, never changed.
        /// Throws when the files are missing or damaged, so a caller can keep its own stand-in.
        /// </summary>
        public BoardingSuitFigure(string member, Transform parent, Material lit, bool workshop = false)
        {
            if (!Looks.TryGetValue(member ?? "", out var look)) throw new ArgumentException("No suit for " + member, nameof(member));
            if (lit == null) throw new ArgumentNullException(nameof(lit));
            light = look.light;
            root = new GameObject("Suit." + member).transform;
            root.SetParent(parent, false);

            // The skeleton, as StoryRig reads it. The body's own skin is never read.
            var file = new Reader(Bytes(look.body), "SDM3");
            int count = file.One<int>();
            var names = new string[count];
            bone = new Transform[count]; rest = new Quaternion[count];
            var stand = new Quaternion[count]; var place = new Vector3[count];
            var bind = new Matrix4x4[count];
            for (int i = 0; i < count; i++)
            {
                names[i] = file.Text();
                int above = file.One<short>();
                var at = file.One<Vector3>();
                var turn = file.One<Quaternion>();
                bone[i] = new GameObject(names[i]).transform;
                bone[i].SetParent(above < 0 ? root : bone[above], false);
                bone[i].localPosition = at; bone[i].localRotation = turn;
                rest[i] = turn;
                stand[i] = above < 0 ? turn : stand[above] * turn;
                place[i] = above < 0 ? at : place[above] + stand[above] * at;
                bind[i] = Matrix4x4.TRS(place[i], stand[i], Vector3.one).inverse;
            }
            Transform Find(string part)
            {
                int index = Array.IndexOf(names, "Bip01 " + part);
                if (index < 0) throw new InvalidOperationException("The suit's skeleton has no " + part);
                return bone[index];
            }
            if (string.Equals(member, "luke", StringComparison.OrdinalIgnoreCase)) deckPose = new Quaternion[count];
            pelvis = Find("Pelvis"); head = Find("Head"); spine2 = Find("Spine2");
            upperL = Find("L UpperArm"); upperR = Find("R UpperArm"); foreL = Find("L Forearm"); foreR = Find("R Forearm");
            handL = Find("L Hand"); handR = Find("R Hand");
            thighL = Find("L Thigh"); thighR = Find("R Thigh"); calfL = Find("L Calf"); calfR = Find("R Calf");
            footL = Find("L Foot"); footR = Find("R Foot");
            height = place[Array.IndexOf(names, "Bip01 Head")].y;

            // The suit, as StorySuit reads it, with every piece on.
            var data = new Reader(Bytes(look.suit), "SUIT");
            int vertices = data.One<int>(), parts = data.One<int>();
            var mesh = Own(new Mesh { name = member + ".suit", indexFormat = IndexFormat.UInt32 });
            mesh.vertices = data.Many<Vector3>(vertices);
            var small = data.Many<Small4>(vertices);
            var normals = new Vector3[vertices];
            for (int i = 0; i < vertices; i++) normals[i] = new Vector3(small[i].x, small[i].y, small[i].z).normalized;
            mesh.normals = normals;
            small = data.Many<Small4>(vertices);
            var along = new Vector4[vertices];
            for (int i = 0; i < vertices; i++) { var t = new Vector3(small[i].x, small[i].y, small[i].z).normalized; along[i] = new Vector4(t.x, t.y, t.z, 1); }
            mesh.tangents = along;
            mesh.uv = data.Many<Vector2>(vertices);
            var who = data.Many<Byte4>(vertices);
            var how = data.Many<Byte4>(vertices);
            var weights = new BoneWeight[vertices];
            for (int i = 0; i < vertices; i++)
                weights[i] = new BoneWeight
                {
                    boneIndex0 = who[i].x, boneIndex1 = who[i].y, boneIndex2 = who[i].z, boneIndex3 = who[i].w,
                    weight0 = how[i].x / 255f, weight1 = how[i].y / 255f, weight2 = how[i].z / 255f, weight3 = how[i].w / 255f
                };
            mesh.boneWeights = weights;
            mesh.bindposes = bind;
            // Pieces: under, plates, light. Their order along the body only matters while a suit grows.
            int shown = Mathf.Min(parts, 3);
            mesh.subMeshCount = shown;
            for (int k = 0; k < parts; k++)
            {
                var piece = data.Many<int>(data.One<int>());
                data.Many<float>(piece.Length / 3);
                if (k < shown) mesh.SetTriangles(piece, k, false);
            }
            mesh.RecalculateBounds();

            under = Textured(lit, "weave_c.jpg", "weave_n.jpg", "weave_m.png", 1, .8f);
            under.SetColor("_BaseColor", look.cloth); under.SetTextureScale("_BaseMap", new Vector2(3.2f, 3.2f));
            plate = Textured(lit, "armor_c.jpg", "armor_n.jpg", "armor_m.png", 1, 1);
            plate.SetColor("_BaseColor", look.plate);
            glow = Own(new Material(lit) { name = member + ".light" });
            glow.SetTexture("_BaseMap", null);
            glow.SetColor("_BaseColor", Color.black);
            glow.SetFloat("_Smoothness", .6f); glow.SetFloat("_Metallic", 0);
            glow.EnableKeyword("_EMISSION");
            glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            glow.SetColor("_EmissionColor", light * 2.6f);

            layer = new GameObject(member + ".suit").AddComponent<SkinnedMeshRenderer>();
            layer.transform.SetParent(root, false);
            layer.sharedMesh = mesh; layer.bones = bone; layer.rootBone = bone[0];
            layer.quality = SkinQuality.Bone4; layer.updateWhenOffscreen = true;
            layer.shadowCastingMode = ShadowCastingMode.On;
            var paints = new[] { under, plate, glow };
            Array.Resize(ref paints, shown);
            layer.sharedMaterials = paints;
            if (workshop)
            {
                try { Helmet = new BoardingHelmet(member, root, lit, Bytes(member.ToLowerInvariant() + ".helmet")); }
                catch { Release(); throw; }
            }
            travelFrom = new Quaternion[count];
            FindKnuckles(names);
            if (workshop) CreateExhaust();
        }

        private T Own<T>(T thing) where T : UnityEngine.Object { owned.Add(thing); return thing; }

        private Material Textured(Material lit, string color, string bumps, string shine, float smooth, float bump)
        {
            var paint = Own(new Material(lit) { name = color });
            paint.SetTexture("_BaseMap", Picture(color, false));
            paint.SetColor("_BaseColor", Color.white);
            paint.SetTexture("_BumpMap", Picture(bumps, true));
            paint.SetFloat("_BumpScale", bump);
            paint.EnableKeyword("_NORMALMAP");
            paint.SetTexture("_MetallicGlossMap", Picture(shine, true));
            paint.EnableKeyword("_METALLICSPECGLOSSMAP");
            paint.SetFloat("_Smoothness", smooth);
            paint.SetFloat("_Metallic", 0);
            paint.SetTextureScale("_BaseMap", Vector2.one); paint.SetTextureOffset("_BaseMap", Vector2.zero);
            return paint;
        }

        /// <summary>Middle of the hips in the parent's space: where a capsule's centre would be.</summary>
        public Vector3 Middle => root.parent != null ? root.parent.InverseTransformPoint(pelvis.position) : pelvis.position;
        /// <summary>Where a helmet sits: the middle of the head, in world space.</summary>
        public Vector3 HeadCentre => head.position + root.up * .07f - root.forward * (.028f * headLift * height);

        /// <summary>
        /// Holds a pose: <paramref name="fly"/> leans into the flight with the arms back and the legs
        /// trailing; <paramref name="work"/> crouches on a hull with both hands working in front.
        /// Both ease in, so phases never snap.
        /// </summary>
        public void Pose(bool fly, bool work, float seconds, bool lessMotion, float overhead = 0, float stroke = 0, float deck = 0,
            float prone = 0, float thrust = 0, float brake = 0, float yank = 0, float bank = 0, float cradle = 0,
            float extension = 1, float strain = 0)
        {
            float dt = Mathf.Max(0, seconds);
            time += dt;
            headLift = 0;
            railHold = 0;
            HelmetRotation = root.rotation;
            if (exhaustRenderer != null && (prone <= 0 || deck >= 1 || overhead >= 1))
                exhaustRenderer.enabled = false;
            flying += ((fly ? 1 : 0) - flying) * (1 - Mathf.Exp(-6 * dt));
            working += ((work ? 1 : 0) - working) * (1 - Mathf.Exp(-6 * dt));
            for (int i = 0; i < bone.Length; i++) bone[i].localRotation = rest[i];

            // In sustained flight there is no need to also solve the old hover pose.
            if (prone + cradle >= 1 && overhead <= 0 && deck <= 0)
            {
                PoseTravel(prone, thrust, brake, yank, bank, cradle, extension, 0, 0, lessMotion);
                return;
            }

            // Solve from the bind pose so the old flight animation cannot twist the
            // shins into the inlay. Only the approach and departure need both poses.
            bool planting = deckPose != null && deck > 0;
            if (planting)
            {
                PlantOnDrone(lessMotion ? 0 : Mathf.Sin(time * 9) * .25f, lessMotion ? 0 : strain);
                if (deck >= 1) return;
                for (int i = 0; i < bone.Length; i++)
                {
                    deckPose[i] = bone[i].localRotation;
                    bone[i].localRotation = rest[i];
                }
            }
            Vector3 up = root.up, ahead = root.forward;
            Vector3 side = upperL.position - upperR.position;
            // The suit's left side, read from its shoulders so a mirrored import can't swap the arms.
            side = Vector3.ProjectOnPlane(side, up).normalized;

            float drift = lessMotion ? 0 : Mathf.Sin(time * 1.3f) * 4;
            float pump = lessMotion ? 0 : Mathf.Sin(time * 2 * Mathf.PI * 1.6f) * 10;
            float hover = Mathf.Max(0, 1 - flying - working);
            for (int s = 0; s < 2; s++)
            {
                Vector3 outward = s == 0 ? side : -side;
                Transform upper = s == 0 ? upperL : upperR, fore = s == 0 ? foreL : foreR, hand = s == 0 ? handL : handR;
                Transform thigh = s == 0 ? thighL : thighR, calf = s == 0 ? calfL : calfR, foot = s == 0 ? footL : footR;
                float sign = s == 0 ? 1 : -1;
                // Arms: hanging loose, swept back for speed, or reaching forward to work.
                Vector3 arm = (-up * .94f + outward * .18f - ahead * .08f) * hover
                    + (-up * .78f - ahead * (.52f + drift * .01f) + outward * .34f) * flying
                    + (Rotate(ahead * .86f - up * .42f + outward * .2f, outward, ahead, pump * sign)) * working;
                float elbow = 18 * hover + 16 * flying + 48 * working;
                // The weak spot is overhead. Brace with both arms, alternating the
                // pressure of the gloves against the seam without moving the latch.
                if (overhead > 0)
                {
                    float press = lessMotion ? 0 : .05f * Mathf.Sin(stroke * 2 * Mathf.PI) * sign;
                    arm = Vector3.Lerp(arm, up * .92f + ahead * (.34f + press) + outward * .33f, overhead);
                    // Luke draws the line ends to his chest, then lets the
                    // springs release his shoulders as the lock comes free.
                    float pull = strain * (lessMotion ? .45f : 1);
                    arm = Vector3.Lerp(arm, outward * .68f - up * .28f + ahead * .45f, pull);
                    elbow = Mathf.Lerp(elbow, 15 + press * 90 + 81 * pull, overhead);
                }
                Aim(upper, fore, arm);
                Bend(fore, hand, (fore.position - upper.position).normalized, ahead * .9f - outward * .3f, elbow);
                // Legs: straight down, trailing behind, or crouched on a hull.
                Vector3 leg = (-up + outward * .05f) * hover + (-up - ahead * .2f + outward * .06f) * flying
                    + (ahead * .72f - up * .7f + outward * .14f) * working;
                float knee = 6 * hover + (28 + drift * sign) * flying + 95 * working;
                leg = Vector3.Lerp(leg, -up + outward * .18f + ahead * (.28f + sign * .14f), overhead);
                knee = Mathf.Lerp(knee, 45 + sign * 10 + (lessMotion ? 0 : 29 * strain), overhead);
                Aim(thigh, calf, leg);
                Bend(calf, foot, (calf.position - thigh.position).normalized, -ahead, knee);
            }
            // The settled drone contact pose below always has the final say.
            if (prone > 0 || cradle > 0)
                PoseTravel(prone, thrust, brake, yank, bank, cradle, extension, overhead, deck, lessMotion);
            if (planting)
                for (int i = 0; i < bone.Length; i++)
                    bone[i].localRotation = Quaternion.Slerp(bone[i].localRotation, deckPose[i], deck);
        }

        // Measured on Luke's skinned gloves and boots against drone.glb at its
        // in-game scale. The rear ridge is 7 cm higher than the panel under his
        // hands. Move the elbows as he works, keeping both palms planted.
        private void PlantOnDrone(float stroke, float strain)
        {
            Quaternion deck = root.rotation * Quaternion.Euler(-DeckLean, 0, 0);
            // Brace through the spine before solving the arms. Both wrists
            // stay planted on the moving deck as the tension builds.
            if (strain > 0)
            {
                // Past seven degrees the fixed wrists are out of reach on
                // the final pull. Finish the stroke with the elbows instead.
                Quaternion brace = Quaternion.AngleAxis(-7 * strain, deck * Vector3.right);
                spine2.rotation = brace * spine2.rotation;
                HelmetRotation = brace * HelmetRotation;
                stroke += .32f * strain;
            }
            Quaternion glove = deck * Quaternion.Euler(-16, 0, 0) * Quaternion.LookRotation(Vector3.up, Vector3.left);
            Quaternion boot = deck * Quaternion.LookRotation(Vector3.up, Vector3.right);
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1 : 1;
                Reach(s == 0 ? upperL : upperR, s == 0 ? foreL : foreR, s == 0 ? handL : handR,
                    pelvis.position + deck * new Vector3(side * .20f, -.2645f, .48f),
                    deck * new Vector3(side * .7f + stroke, 0, -1), glove);
                Reach(s == 0 ? thighL : thighR, s == 0 ? calfL : calfR, s == 0 ? footL : footR,
                    pelvis.position + deck * new Vector3(side * .10f, -.075f, -.08f),
                    deck * new Vector3(side * .10f, -1, .60f), boot);
            }
        }

        // Intersect the two bone-length spheres in the plane of the bend.
        // Pin the left glove against the moving cover and drive the right
        // wrist down the injector shaft. Pause holds the same joint solution.
        internal void PumpGel(BoardingGoo gel, bool reduced)
        {
            GooPressure p = gel.Pressure;
            if (p.Grip <= 0) return;
            Transform socket = gel.Face;
            for (int side = -1; side <= 1; side += 2)
            {
                bool pump = side > 0;
                var upper = pump ? upperR : upperL;
                var fore = pump ? foreR : foreL;
                var hand = pump ? handR : handL;
                var a = upper.localRotation; var b = fore.localRotation; var c = hand.localRotation;
                Vector3 outboard = socket.right * side;
                Vector3 axis = (socket.up - outboard * .48f - socket.forward * .28f).normalized;
                float stroke = p.Stroke * (reduced ? .55f : 1);
                Vector3 grip = pump ? gel.Inlet - axis * (.211f - .119f * stroke) : gel.Brace;
                Quaternion glove = Quaternion.LookRotation(-outboard, socket.forward * side);
                Vector3 wrist = grip - glove * (Vector3.left * (.044f * height));
                Reach(upper, fore, hand, wrist, outboard + socket.forward * .38f - socket.up * .35f, glove);
                upper.localRotation = Quaternion.Slerp(a, upper.localRotation, p.Grip);
                fore.localRotation = Quaternion.Slerp(b, fore.localRotation, p.Grip);
                hand.localRotation = Quaternion.Slerp(c, hand.localRotation, p.Grip);
            }
        }

        private static void Reach(Transform upper, Transform lower, Transform tip, Vector3 target, Vector3 pole, Quaternion rotation)
        {
            Vector3 to = target - upper.position;
            float a = (lower.position - upper.position).sqrMagnitude;
            float b = (tip.position - lower.position).sqrMagnitude;
            float length = to.magnitude;
            if (length < .0001f) return;
            float along = (a - b + to.sqrMagnitude) / (2 * length);
            Vector3 bend = Vector3.ProjectOnPlane(pole, to).normalized;
            Aim(upper, lower, to * (along / length) + bend * Mathf.Sqrt(Mathf.Max(0, a - along * along)));
            Aim(lower, tip, target - lower.position);
            tip.rotation = rotation;
        }

        private static Vector3 Rotate(Vector3 direction, Vector3 outward, Vector3 ahead, float degrees)
        {
            // Raise and lower a reach about the shoulder's side line.
            float r = degrees * Mathf.Deg2Rad;
            Vector3 d = direction.normalized, axis = outward.normalized;
            return d * Mathf.Cos(r) + Vector3.Cross(axis, d) * Mathf.Sin(r) + axis * Vector3.Dot(axis, d) * (1 - Mathf.Cos(r));
        }

        private static void Aim(Transform joint, Transform child, Vector3 direction)
        {
            Vector3 now = child.position - joint.position;
            if (now.sqrMagnitude < 1e-10f || direction.sqrMagnitude < 1e-10f) return;
            joint.rotation = Quaternion.FromToRotation(now, direction) * joint.rotation;
        }

        private static void Bend(Transform joint, Transform child, Vector3 along, Vector3 toward, float degrees)
        {
            Vector3 fold = Vector3.ProjectOnPlane(toward, along);
            if (fold.sqrMagnitude < 1e-8f) return;
            float r = degrees * Mathf.Deg2Rad;
            Aim(joint, child, along * Mathf.Cos(r) + fold.normalized * Mathf.Sin(r));
        }

        /// <summary>The light breathes as it does in chapter one.</summary>
        public void Glow(float seconds, bool lessMotion)
        {
            float breath = lessMotion ? 1 : 1 + .16f * Mathf.Sin(time * 1.9f);
            glow.SetColor("_EmissionColor", light * (2.6f * breath));
        }

        private static void Dispose(UnityEngine.Object item)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(item);
            else UnityEngine.Object.DestroyImmediate(item);
        }

        public void Release()
        {
            Helmet?.Release();
            foreach (var thing in owned) if (thing != null) Dispose(thing);
            owned.Clear();
            if (root != null) Dispose(root.gameObject);
        }
    }
}
