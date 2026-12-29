using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.Dogfight
{
    // A camera-facing core with two wound filaments and a solid grapnel. All
    // coordinates are on the current ship and wrists, even in a banking turn.
    // No spring or timing here is allowed to move the pilot or select a target.
    sealed class BoardingLine
    {
        readonly GameObject rig;
        readonly Material graphite, silver, aqua, pearl, halo;
        readonly Mesh ferrule;
        readonly Spool primary, secondary;
        bool retractable, prying;
        float lockStart;
        Vector3 loose;

        public BoardingLine(Transform parent)
        {
            rig = new GameObject("Boarding tether");
            rig.transform.SetParent(parent, false);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var energy = Shader.Find("SpaceDragon/Dogfight/Weapon Energy");
            graphite = Metal(lit, "Woven graphite", new Color(.065f, .115f, .17f));
            silver = Metal(lit, "Grapnel • nickel", new Color(.55f, .68f, .8f));
            aqua = Filament(energy, "Braid • tracer");
            pearl = Filament(energy, "Braid • silver");
            halo = Filament(energy, "Braid • sheath");
            ferrule = MakeFerrule();
            primary = new Spool(this, "Right wrist");
            secondary = new Spool(this, "Left wrist");
            Hide();
        }

        static Material Metal(Shader shader, string label, Color color)
        {
            var mat = new Material(shader) { name = label };
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", .54f);
            mat.SetFloat("_Smoothness", .65f);
            return mat;
        }

        static Material Filament(Shader shader, string label)
        {
            var mat = new Material(shader) { name = label };
            mat.SetFloat("_Flame", 0);
            return mat;
        }

        // A cast covers the last 320 ms to tether range. Leave the last bit
        // unspooled until BoardingState confirms actual contact. Slowing or
        // steering away shortens an uncommitted cast instead of grabbing air.
        internal static float Cast(float remaining, float closing)
        {
            if (closing <= .01f) return 0;
            float phase = Mathf.Clamp01(1 - remaining / Mathf.Min(32, .32f * closing));
            // Finger-length feed as the launcher opens, then let the head
            // race away. A linear launch would be several metres out by frame 1.
            return .006f * BoardingState.Ramp(0, .24f, phase) + .979f * BoardingState.Ramp(.24f, 1, phase);
        }

        void Tint(float tension, float heat, float visibility)
        {
            pearl.SetColor("_Tint", new Color(1.37f, 1.53f, 1.63f, visibility));
            aqua.SetColor("_Tint", Color.Lerp(new Color(.05f, .82f, 1.5f, visibility),
                new Color(1.8f, .57f, .09f, visibility), heat));
            halo.SetColor("_Tint", Color.Lerp(new Color(.07f, .52f, 1.1f),
                new Color(1.24f, .33f, .055f), heat) * new Color(1, 1, 1, (.16f + .18f * tension) * visibility));
        }

        public void CastTo(Vector3 wrist, Vector3 latch, float paid, float pull, float yank, float reel, bool quiet)
        {
            float portion = paid * (1 - reel);
            if (portion <= 0) { Hide(); return; }
            retractable = true;
            prying = false;
            loose = (latch - wrist) * portion;
            float tension = BoardingState.Ramp(0, .48f, pull);
            float slack = Mathf.Max(1 - tension, reel);
            float travel = paid * .74f + pull + reel;
            float flare = quiet ? 0 : yank;
            float lockIn = paid < 1 ? 0 : (1 - reel) * (.56f + .44f * tension);
            Tint(flare, 0, BoardingState.Ramp(0, .08f, portion));
            primary.Draw(wrist, wrist + loose, .029f, slack, travel, lockIn, quiet);
            secondary.Hide();
        }

        // Early recall: let the distal end run back down the same bearing
        // instead of losing the entire length of cable on the recall frame.
        public void Recall(Vector3 wrist, float elapsed, bool quiet)
        {
            if (!retractable || elapsed >= .20f) { Hide(); return; }
            float left = 1 - BoardingState.Ramp(0, .20f, elapsed);
            Tint(0, 0, left);
            primary.Draw(wrist, wrist + loose * left, .025f, 1 - left, 1 - left, 0, quiet);
        }

        public void Pry(Vector3 left, Vector3 right, Vector3 lockCentre, Vector3 spread,
            float strain, float progress, bool quiet)
        {
            retractable = false;
            // Right wrist hooks first. The other catches the opposite end of
            // the lock. A paused work hold freezes the cable lay and tension.
            // The crossbar may not be visible until the landing has finished.
            // Use the work remaining at that instant for the two short casts.
            if (!prying) { lockStart = progress; prying = true; }
            float stroke = Mathf.InverseLerp(lockStart, 1, progress);
            float release = BoardingState.Ramp(.945f, 1, stroke);
            float r = BoardingState.Ramp(.005f, .115f, stroke) * (1 - release);
            float l = BoardingState.Ramp(.068f, .185f, stroke) * (1 - release);
            float slack = 1 - BoardingState.Ramp(.18f, .58f, stroke) + release;
            float tension = quiet ? .4f * strain : strain;
            Tint(tension, tension, Mathf.Clamp01(8 * r));
            primary.Draw(right, Vector3.Lerp(right, lockCentre + spread, r), .018f,
                slack, progress, r, quiet);
            secondary.Draw(left, Vector3.Lerp(left, lockCentre - spread, l), .018f,
                slack, progress, l, quiet);
        }

        // Turn a stepped metal sleeve and make four flukes around its nose.
        // +Z=0 at the very tip so it never extends through the latch plate.
        static Mesh MakeFerrule()
        {
            const int sides = 16;
            float[] z = { -3f, -2.7f, -2.4f, -2.35f, -1.4f, -.5f, -.2f, 0 };
            float[] radius = { .24f, .49f, .49f, .30f, .34f, .77f, .54f, .01f };
            Vector3[] points = new Vector3[z.Length * sides];
            int[] tris = new int[(z.Length - 1) * sides * 6];
            int next = 0;
            for (int i = 0; i < sides; i++)
            {
                float angle = i * (2 * Mathf.PI / sides);
                Vector3 ray = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                for (int j = 0; j < z.Length; j++)
                {
                    int a = j * sides + i, b = j * sides + (i + 1) % sides;
                    float barb = j == 5 && i % 4 == 0 ? 1.48f : 1;
                    points[a] = ray * (radius[j] * barb) + Vector3.forward * z[j];
                    if (j == z.Length - 1) continue;
                    tris[next++] = a; tris[next++] = b; tris[next++] = a + sides;
                    tris[next++] = b; tris[next++] = b + sides; tris[next++] = a + sides;
                }
            }
            var mesh = new Mesh { name = "Four-fluke tether tip" };
            mesh.vertices = points;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            return mesh;
        }

        sealed class Spool
        {
            const int Count = 81, Rim = 16;
            readonly Vector3[] spine = new Vector3[Count], tracer = new Vector3[Count], braid = new Vector3[Count];
            readonly Vector3[] collar = new Vector3[Rim + 1];
            readonly GameObject assembly;
            readonly LineRenderer sleeve, shadow, inner, outer, rim;
            readonly Transform hook;

            public Spool(BoardingLine owner, string name)
            {
                assembly = new GameObject(name);
                assembly.transform.SetParent(owner.rig.transform, false);
                shadow = Strand("Cable", owner.graphite);
                shadow.generateLightingData = true;
                inner = Strand("Wound silver", owner.pearl);
                outer = Strand("Wound tracer", owner.aqua);
                sleeve = Strand("Sheath", owner.halo);
                rim = Strand("Latch ring", owner.aqua, Rim + 1);
                hook = new GameObject("Grapnel").transform;
                hook.SetParent(assembly.transform, false);
                hook.gameObject.AddComponent<MeshFilter>().sharedMesh = owner.ferrule;
                var head = hook.gameObject.AddComponent<MeshRenderer>();
                head.sharedMaterial = owner.silver;
                head.shadowCastingMode = ShadowCastingMode.Off;
            }

            LineRenderer Strand(string name, Material material, int count = Count)
            {
                var beam = new GameObject(name).AddComponent<LineRenderer>();
                beam.transform.SetParent(assembly.transform, false);
                beam.sharedMaterial = material;
                beam.useWorldSpace = true;
                beam.receiveShadows = false;
                beam.shadowCastingMode = ShadowCastingMode.Off;
                beam.positionCount = count;
                return beam;
            }

            public void Draw(Vector3 palm, Vector3 tip, float width, float slack, float travel, float locked, bool quiet)
            {
                Vector3 span = tip - palm;
                float length = span.magnitude;
                if (length < .035f) { Hide(); return; }
                if (!assembly.activeSelf) assembly.SetActive(true);
                Vector3 axis = span / length;
                Vector3 side = Vector3.Cross(axis, Mathf.Abs(axis.y) < .93f ? Vector3.up : Vector3.forward).normalized;
                Vector3 up = Vector3.Cross(side, axis);
                float far = Mathf.Clamp(.0025f * length, width, .17f);
                float bend = Mathf.Min(length * .21f, 1.38f) * slack * (quiet ? .2f : 1);
                float phase = quiet ? 0 : travel * 4;
                // Concentrate samples at the wrist. Beyond the first few
                // metres the weave converges into a single readable strand.
                float pitch = Mathf.Min(1, length * 1.6f);
                float bias = Mathf.Clamp01((length - 1) / 10);
                for (int i = 0; i < Count; i++)
                {
                    float t = i / (Count - 1f);
                    float u = Mathf.Lerp(t, t * t, bias);
                    float wave = Mathf.Sin(Mathf.PI * u);
                    Vector3 arc = up * Mathf.Sin(phase - u * 5) + side * Mathf.Cos(phase - u * 8);
                    Vector3 at = palm + span * u + arc * (bend * wave);
                    float angle = t * pitch * (Mathf.PI * 15) - phase;
                    float radius = Mathf.Lerp(width, far, t) * .56f * Mathf.Min(1, Mathf.Min(i, Count - 1 - i) * .5f);
                    Vector3 winding = (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * radius;
                    spine[i] = at;
                    tracer[i] = at + winding;
                    braid[i] = at - winding;
                }
                Set(shadow, spine, width, far, .91f);
                Set(inner, braid, width, far, .63f);
                Set(outer, tracer, width, far, .71f);
                Set(sleeve, spine, width, far, 2.45f);

                Vector3 heading = (tip - spine[Count - 2]).normalized;
                float size = Mathf.Min(.29f * length, far * (1.6f + .55f * locked));
                hook.SetPositionAndRotation(tip, Quaternion.LookRotation(heading, up));
                hook.localScale = Vector3.one * size;
                Vector3 ring = tip - heading * (size * .72f);
                for (int i = 0; i <= Rim; i++)
                {
                    float angle = i * (2 * Mathf.PI / Rim);
                    collar[i] = ring + (hook.right * Mathf.Cos(angle) + hook.up * Mathf.Sin(angle)) * size * (.61f + .48f * locked);
                }
                Set(rim, collar, size, size, .37f);
            }

            static void Set(LineRenderer strand, Vector3[] points, float start, float end, float scale)
            {
                strand.startWidth = start * scale;
                strand.endWidth = end * scale;
                strand.SetPositions(points);
            }

            public void Hide() { if (assembly.activeSelf) assembly.SetActive(false); }
        }

        public void Hide()
        {
            retractable = prying = false;
            primary.Hide();
            secondary.Hide();
        }

        public void Release()
        {
            Release(rig); Release(graphite); Release(silver); Release(aqua);
            Release(pearl); Release(halo); Release(ferrule);
        }

        static void Release(Object item)
        {
            if (Application.isPlaying) Object.Destroy(item);
            else Object.DestroyImmediate(item);
        }
    }
}
